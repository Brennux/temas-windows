// Prévia ao vivo das janelas de um app (miniaturas do DWM, as mesmas da barra do
// Windows). Aparece ao parar o mouse sobre um ícone ou ao clicar num app com várias janelas.
// A janela não é transparente (o DWM não desenha miniaturas em janelas "layered").
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace HeroDock
{
    internal class JanelaPrevia : Window
    {
        private const double LARGURA_CARTAO = 224;
        private const double ALTURA_MINIATURA = 126;

        private class Cartao
        {
            public InfoJanela Janela;
            public Border Area;
            public IntPtr Miniatura;
        }

        private readonly Controlador ctl;
        private readonly StackPanel painel;
        private readonly List<Cartao> cartoes = new List<Cartao>();
        private readonly DispatcherTimer vigia;
        private IntPtr hwnd;
        private Rect origem = Rect.Empty;   // retângulo (px) do ícone na dock
        private DateTime foraDesde = DateTime.MinValue;
        private string assinatura = "";
        public string ChaveAtual;
        public PainelDock PainelAtual;

        private const int WM_MOUSEACTIVATE = 0x21;

        public JanelaPrevia(Controlador ctl)
        {
            this.ctl = ctl;
            Title = "HeroDock - Prévia";
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            SizeToContent = SizeToContent.WidthAndHeight;
            BorderThickness = new Thickness(1);
            SetResourceReference(BackgroundProperty, "Previa.Fundo");
            SetResourceReference(BorderBrushProperty, "Borda");

            painel = new StackPanel();
            painel.Orientation = Orientation.Horizontal;
            painel.Margin = new Thickness(6);
            Content = painel;

            vigia = new DispatcherTimer();
            vigia.Interval = TimeSpan.FromMilliseconds(100);
            vigia.Tick += delegate { Vigiar(); };

            SourceInitialized += delegate
            {
                hwnd = new WindowInteropHelper(this).Handle;
                Nativo.AdicionarEstiloEx(hwnd, Nativo.WS_EX_NOACTIVATE | Nativo.WS_EX_TOOLWINDOW);
                Nativo.CantosArredondados(hwnd);
                HwndSource.FromHwnd(hwnd).AddHook(delegate (IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
                {
                    if (msg == WM_MOUSEACTIVATE) { handled = true; return new IntPtr(3); }
                    return IntPtr.Zero;
                });
            };
        }

        public IntPtr Hwnd { get { return hwnd; } }
        public int Cartoes { get { return cartoes.Count; } }
        public int MiniaturasRegistradas { get { return cartoes.Count(c => c.Miniatura != IntPtr.Zero); } }

        public void Mostrar(PainelDock p, ItemDock it)
        {
            var r = p.RetanguloNaTela(it);
            if (r.IsEmpty || it.Janelas.Count == 0) return;
            ChaveAtual = it.Chave;
            PainelAtual = p;
            origem = r;
            Montar(it);
            if (!IsVisible)
            {
                Left = -10000;
                Top = -10000;
                Show();
            }
            UpdateLayout();
            Posicionar(p);
            foraDesde = DateTime.MinValue;
            vigia.Start();
            Dispatcher.BeginInvoke(new Action(RegistrarMiniaturas), DispatcherPriority.Loaded);
        }

        // Chamado quando o estado muda: refaz os cartões se as janelas do app mudaram.
        public void Sincronizar(ItemDock it)
        {
            if (!IsVisible) return;
            if (it == null || it.Janelas.Count == 0) { Esconder(); return; }
            string sig = string.Join(",", it.Janelas.Select(j => j.Hwnd.ToInt64().ToString()));
            if (sig == assinatura)
            {
                foreach (var c in cartoes)
                {
                    var t = c.Area.Tag as TextBlock;
                    if (t != null) t.Text = c.Janela.Titulo;
                }
                return;
            }
            Mostrar(PainelAtual, it);
        }

        private void Montar(ItemDock it)
        {
            LimparMiniaturas();
            painel.Children.Clear();
            cartoes.Clear();
            assinatura = string.Join(",", it.Janelas.Select(j => j.Hwnd.ToInt64().ToString()));
            foreach (var j in it.Janelas) painel.Children.Add(CriarCartao(it, j));
        }

        private FrameworkElement CriarCartao(ItemDock it, InfoJanela j)
        {
            var c = new Cartao();
            c.Janela = j;

            var b = new Border();
            b.Width = LARGURA_CARTAO;
            b.Margin = new Thickness(3);
            b.Padding = new Thickness(8, 6, 8, 8);
            b.CornerRadius = new CornerRadius(8);
            b.Cursor = Cursors.Hand;
            Ui.Realce(b);

            var pilha = new DockPanel();
            var topo = new DockPanel();
            topo.Height = 26;
            DockPanel.SetDock(topo, Dock.Top);

            var icone = Ui.NovaImagem(16);
            icone.Margin = new Thickness(0, 0, 8, 0);
            Ui.CarregarIcone(icone, it.CaminhoIcone, 16, it.Nome, it.App != null ? it.App.Alvo : null);
            DockPanel.SetDock(icone, Dock.Left);
            topo.Children.Add(icone);

            var fechar = Ui.BotaoGlifo("", 9, "Fechar", delegate
            {
                Nativo.PostMessage(j.Hwnd, Nativo.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                if (ctl != null) ctl.AtualizarEmBreve();
            });
            fechar.Width = 24;
            fechar.Height = 24;
            DockPanel.SetDock(fechar, Dock.Right);
            topo.Children.Add(fechar);

            var titulo = Ui.Texto(j.Titulo, 12, "Cor.Texto");
            titulo.VerticalAlignment = VerticalAlignment.Center;
            topo.Children.Add(titulo);

            var area = new Border();
            area.Height = ALTURA_MINIATURA;
            area.Margin = new Thickness(0, 6, 0, 0);
            area.Tag = titulo;
            c.Area = area;

            pilha.Children.Add(topo);
            pilha.Children.Add(area);
            b.Child = pilha;
            b.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                Esconder();
                if (ctl != null) ctl.Focar(j.Hwnd);
            };
            b.MouseDown += delegate (object s, MouseButtonEventArgs e)
            {
                if (e.ChangedButton != MouseButton.Middle) return;
                e.Handled = true;
                Nativo.PostMessage(j.Hwnd, Nativo.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                if (ctl != null) ctl.AtualizarEmBreve();
            };
            cartoes.Add(c);
            return b;
        }

        private void Posicionar(PainelDock p)
        {
            double esc = Ui.Escala;
            double w = ActualWidth * esc, h = ActualHeight * esc;
            var tela = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)origem.Left + 1, (int)origem.Top + 1)).Bounds;
            double x = origem.Left + origem.Width / 2 - w / 2;
            x = Math.Max(tela.Left + 8, Math.Min(x, tela.Right - w - 8));
            double topoDock = p.TopoDoFundoNaTela();
            double y = Math.Min(origem.Top, topoDock) - h - 10 * esc;
            Left = x / esc;
            Top = y / esc;
        }

        private void RegistrarMiniaturas()
        {
            if (!IsVisible || hwnd == IntPtr.Zero) return;
            double esc = Ui.Escala;
            foreach (var c in cartoes)
            {
                if (c.Miniatura == IntPtr.Zero)
                {
                    IntPtr t;
                    if (Nativo.DwmRegisterThumbnail(hwnd, c.Janela.Hwnd, out t) != 0) continue;
                    c.Miniatura = t;
                }
                Nativo.SIZE fonte;
                Nativo.DwmQueryThumbnailSourceSize(c.Miniatura, out fonte);
                if (fonte.cx <= 0 || fonte.cy <= 0) continue;

                var pos = c.Area.TranslatePoint(new Point(0, 0), this);
                double aw = c.Area.ActualWidth * esc, ah = c.Area.ActualHeight * esc;
                double k = Math.Min(aw / fonte.cx, ah / fonte.cy);
                double dw = fonte.cx * k, dh = fonte.cy * k;
                double dx = pos.X * esc + (aw - dw) / 2, dy = pos.Y * esc + (ah - dh) / 2;

                var props = new Nativo.DWM_THUMBNAIL_PROPERTIES();
                props.dwFlags = Nativo.DWM_TNP_RECTDESTINATION | Nativo.DWM_TNP_VISIBLE | Nativo.DWM_TNP_OPACITY | Nativo.DWM_TNP_SOURCECLIENTAREAONLY;
                props.rcDestination.Left = (int)Math.Round(dx);
                props.rcDestination.Top = (int)Math.Round(dy);
                props.rcDestination.Right = (int)Math.Round(dx + dw);
                props.rcDestination.Bottom = (int)Math.Round(dy + dh);
                props.opacity = 255;
                props.fVisible = true;
                props.fSourceClientAreaOnly = false;
                Nativo.DwmUpdateThumbnailProperties(c.Miniatura, ref props);
            }
        }

        private void LimparMiniaturas()
        {
            foreach (var c in cartoes)
            {
                if (c.Miniatura != IntPtr.Zero) Nativo.DwmUnregisterThumbnail(c.Miniatura);
                c.Miniatura = IntPtr.Zero;
            }
        }

        // Fecha quando o mouse sai do ícone e da prévia por um instante.
        private void Vigiar()
        {
            Nativo.POINT p;
            Nativo.GetCursorPos(out p);
            bool dentro = false;
            Nativo.RECT r;
            if (hwnd != IntPtr.Zero && Nativo.GetWindowRect(hwnd, out r))
            {
                // inclui a faixa entre a prévia e o ícone
                bool naPrevia = p.X >= r.Left && p.X < r.Right && p.Y >= r.Top && p.Y < r.Bottom;
                bool naPonte = p.X >= origem.Left && p.X < origem.Right && p.Y >= r.Bottom && p.Y < origem.Bottom;
                dentro = naPrevia || naPonte;
            }
            if (dentro) { foraDesde = DateTime.MinValue; return; }
            if (foraDesde == DateTime.MinValue) { foraDesde = DateTime.Now; return; }
            if ((DateTime.Now - foraDesde).TotalMilliseconds > 350) Esconder();
        }

        public void Esconder()
        {
            vigia.Stop();
            LimparMiniaturas();
            ChaveAtual = null;
            if (IsVisible) Hide();
        }
    }
}
