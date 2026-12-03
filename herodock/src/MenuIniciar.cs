// Menu Iniciar do HeroDock: busca (apps, arquivos e web), apps fixados, recentes,
// lista de todos os apps e menu de energia. Abre pelo botão da dock ou pela tecla Windows.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace HeroDock
{
    internal class MenuIniciar : Window
    {
        public const double LARGURA = 640;
        public const double ALTURA = 700;
        private const double SOMBRA = 26;
        private const int COLUNAS = 6;
        private const int MAX_FIXADOS = 18;

        [DllImport("powrprof.dll")] private static extern bool SetSuspendState(bool hibernar, bool forcar, bool semDespertar);

        private class Linha
        {
            public Border Visual;
            public Action Abrir;
        }

        private readonly Controlador ctl;
        private readonly Estado estado;
        private readonly Grid externo;
        private readonly TranslateTransform deslize = new TranslateTransform();
        private TextBox busca;
        private TextBlock dica, nomeUsuario, letraAvatar;
        private FrameworkElement vistaInicio, vistaTodos, vistaBusca, vistaAtual, vistaAnterior;
        private WrapPanel fixados;
        private UniformGrid recentes;
        private StackPanel listaTodos, listaBusca, secaoArquivos;
        private ScrollViewer rolagemTodos, rolagemBusca;
        private bool todosMontado;
        private readonly List<Linha> resultados = new List<Linha>();
        private int selecionado;
        private int geracao;
        private readonly DispatcherTimer atrasoArquivos;
        private IntPtr hwnd;

        public List<string> RecentesFixos;   // usado no modo --previa (não mostra seus arquivos)

        public MenuIniciar(Controlador ctl, Estado estado)
        {
            this.ctl = ctl;
            this.estado = estado;
            Title = "HeroDock - Iniciar";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            UseLayoutRounding = true;
            Width = LARGURA + SOMBRA * 2;
            Height = ALTURA + SOMBRA * 2;
            FontFamily = Ui.FonteTexto;

            externo = new Grid();
            externo.Width = LARGURA;
            externo.Height = ALTURA;
            externo.Margin = new Thickness(SOMBRA);
            externo.RenderTransform = deslize;

            // Sombra numa camada própria (assim o efeito não borra o texto do menu).
            var sombra = new Border();
            sombra.CornerRadius = new CornerRadius(16);
            sombra.SetResourceReference(Border.BackgroundProperty, "Previa.Fundo");
            var efeito = new DropShadowEffect();
            efeito.BlurRadius = 30;
            efeito.ShadowDepth = 6;
            efeito.Direction = 270;
            efeito.Opacity = 0.6;
            efeito.Color = Colors.Black;
            sombra.Effect = efeito;
            externo.Children.Add(sombra);

            var raiz = new Border();
            raiz.CornerRadius = new CornerRadius(16);
            raiz.BorderThickness = new Thickness(1.5);
            raiz.SetResourceReference(Border.BackgroundProperty, "Menu.Fundo");
            raiz.SetResourceReference(Border.BorderBrushProperty, "Borda");
            var camadas = new Grid();
            var arte = new Border();
            arte.CornerRadius = new CornerRadius(15);
            arte.SetResourceReference(Border.BackgroundProperty, "Menu.Arte");
            camadas.Children.Add(arte);

            var principal = new DockPanel();
            principal.Children.Add(CriarCaixaBusca());
            principal.Children.Add(CriarRodape());
            var conteudo = new Grid();
            conteudo.Margin = new Thickness(24, 6, 24, 12);
            vistaInicio = CriarInicio();
            vistaTodos = CriarTodos();
            vistaBusca = CriarResultados();
            conteudo.Children.Add(vistaInicio);
            conteudo.Children.Add(vistaTodos);
            conteudo.Children.Add(vistaBusca);
            principal.Children.Add(conteudo);
            camadas.Children.Add(principal);
            raiz.Child = camadas;
            externo.Children.Add(raiz);
            Content = externo;
            MostrarVista(vistaInicio);

            atrasoArquivos = new DispatcherTimer();
            atrasoArquivos.Interval = TimeSpan.FromMilliseconds(250);
            atrasoArquivos.Tick += delegate { atrasoArquivos.Stop(); BuscarArquivos(); };

            Deactivated += delegate { Esconder(); };
            PreviewKeyDown += AoTeclar;
            SourceInitialized += delegate
            {
                hwnd = new WindowInteropHelper(this).Handle;
                Nativo.AdicionarEstiloEx(hwnd, Nativo.WS_EX_TOOLWINDOW);
            };
        }

        public IntPtr Hwnd { get { return hwnd; } }

        // ------------------------------------------------------------ partes fixas

        private FrameworkElement CriarCaixaBusca()
        {
            var caixa = new Border();
            caixa.Height = 46;
            caixa.CornerRadius = new CornerRadius(23);
            caixa.Margin = new Thickness(24, 24, 24, 10);
            caixa.BorderThickness = new Thickness(1);
            caixa.SetResourceReference(Border.BackgroundProperty, "Menu.Caixa");
            caixa.SetResourceReference(Border.BorderBrushProperty, "Borda");
            DockPanel.SetDock(caixa, Dock.Top);

            var g = new Grid();
            var lupa = Ui.Glifo("", 15);
            lupa.HorizontalAlignment = HorizontalAlignment.Left;
            lupa.Margin = new Thickness(18, 0, 0, 0);
            lupa.SetResourceReference(TextBlock.ForegroundProperty, "Cor.Destaque");

            dica = new TextBlock();
            dica.Margin = new Thickness(50, 0, 18, 0);
            dica.VerticalAlignment = VerticalAlignment.Center;
            dica.FontSize = 14.5;
            dica.FontStyle = FontStyles.Italic;
            dica.IsHitTestVisible = false;
            dica.TextTrimming = TextTrimming.CharacterEllipsis;
            dica.SetResourceReference(TextBlock.TextProperty, "Tema.FrasePesquisa");
            dica.SetResourceReference(TextBlock.ForegroundProperty, "Cor.TextoSuave");

            busca = new TextBox();
            busca.Margin = new Thickness(46, 0, 18, 0);
            busca.VerticalAlignment = VerticalAlignment.Center;
            busca.FontSize = 15;
            busca.BorderThickness = new Thickness(0);
            busca.Background = Brushes.Transparent;
            busca.SetResourceReference(Control.ForegroundProperty, "Cor.Texto");
            busca.SetResourceReference(TextBoxBase.CaretBrushProperty, "Cor.Destaque");
            busca.SetResourceReference(TextBoxBase.SelectionBrushProperty, "Cor.Destaque");
            busca.TextChanged += delegate { AoDigitar(); };

            g.Children.Add(lupa);
            g.Children.Add(dica);
            g.Children.Add(busca);
            caixa.Child = g;
            return caixa;
        }

        private FrameworkElement CriarRodape()
        {
            var rodape = new Border();
            rodape.Height = 64;
            rodape.CornerRadius = new CornerRadius(0, 0, 15, 15);
            rodape.Padding = new Thickness(18, 0, 18, 0);
            rodape.SetResourceReference(Border.BackgroundProperty, "Menu.Rodape");
            DockPanel.SetDock(rodape, Dock.Bottom);

            var dp = new DockPanel();
            dp.LastChildFill = false;

            var usuario = new StackPanel();
            usuario.Orientation = Orientation.Horizontal;
            usuario.Margin = new Thickness(6, 4, 10, 4);
            var avatar = new Grid();
            avatar.Width = 34;
            avatar.Height = 34;
            var circulo = new Ellipse();
            circulo.SetResourceReference(Shape.FillProperty, "Cor.Destaque");
            letraAvatar = new TextBlock();
            letraAvatar.FontSize = 15;
            letraAvatar.FontWeight = FontWeights.Bold;
            letraAvatar.HorizontalAlignment = HorizontalAlignment.Center;
            letraAvatar.VerticalAlignment = VerticalAlignment.Center;
            letraAvatar.SetResourceReference(TextBlock.ForegroundProperty, "Previa.Fundo");
            avatar.Children.Add(circulo);
            avatar.Children.Add(letraAvatar);
            nomeUsuario = Ui.Texto("", 13.5, "Cor.Texto");
            nomeUsuario.FontWeight = FontWeights.SemiBold;
            nomeUsuario.Margin = new Thickness(12, 0, 0, 0);
            nomeUsuario.VerticalAlignment = VerticalAlignment.Center;
            usuario.Children.Add(avatar);
            usuario.Children.Add(nomeUsuario);
            var botaoUsuario = Ui.Botao(usuario, "Sua conta", delegate { Esconder(); Catalogo.Executar("ms-settings:yourinfo", null); });
            botaoUsuario.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(botaoUsuario, Dock.Left);
            dp.Children.Add(botaoUsuario);
            DefinirUsuario(Ui.Capitalizar(Environment.UserName));

            Border energia = null;
            energia = Ui.BotaoGlifo("", 16, "Energia", delegate { MenuEnergia(energia); });
            var config = Ui.BotaoGlifo("", 16, "Configurações", delegate { Esconder(); Catalogo.Executar("ms-settings:", null); });
            var arquivos = Ui.BotaoGlifo("", 16, "Explorador de Arquivos", delegate { Esconder(); Catalogo.Executar("explorer.exe", null); });
            foreach (var b in new[] { energia, config, arquivos })
            {
                b.Margin = new Thickness(4, 0, 0, 0);
                b.VerticalAlignment = VerticalAlignment.Center;
                DockPanel.SetDock(b, Dock.Right);
                dp.Children.Add(b);
            }
            rodape.Child = dp;
            return rodape;
        }

        public void DefinirUsuario(string nome)
        {
            nomeUsuario.Text = nome;
            letraAvatar.Text = string.IsNullOrEmpty(nome) ? "?" : nome.Substring(0, 1).ToUpperInvariant();
        }

        private void MenuEnergia(Border alvo)
        {
            var cm = new ContextMenu();
            cm.Items.Add(Ui.Item("Bloquear", delegate { Esconder(); Nativo.LockWorkStation(); }));
            cm.Items.Add(Ui.Item("Suspender", delegate { Esconder(); SetSuspendState(false, false, false); }));
            cm.Items.Add(Ui.Item("Sair (encerrar sessão)", delegate { Nativo.ExitWindowsEx(0, 0); }));
            cm.Items.Add(new Separator());
            cm.Items.Add(Ui.Item("Reiniciar", delegate { Desligar("/r /t 0"); }));
            cm.Items.Add(Ui.Item("Desligar", delegate { Desligar("/s /t 0"); }));
            cm.PlacementTarget = alvo;
            cm.Placement = PlacementMode.Top;
            cm.IsOpen = true;
        }

        private void Desligar(string args)
        {
            try
            {
                var psi = new ProcessStartInfo("shutdown.exe", args);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                Process.Start(psi);
            }
            catch (Exception ex) { Registro.Erro("Não consegui desligar/reiniciar", ex); }
        }

        // ------------------------------------------------------------ vistas

        private FrameworkElement Cabecalho(string titulo, string botao, string glifo, bool glifoAntes, Action acao)
        {
            var dp = new DockPanel();
            dp.Height = 30;
            DockPanel.SetDock(dp, Dock.Top);
            if (botao != null)
            {
                var sp = new StackPanel();
                sp.Orientation = Orientation.Horizontal;
                var t = Ui.Texto(botao, 12, "Cor.Texto");
                t.VerticalAlignment = VerticalAlignment.Center;
                var g = Ui.Glifo(glifo, 9);
                g.Margin = glifoAntes ? new Thickness(0, 1, 8, 0) : new Thickness(8, 1, 0, 0);
                if (glifoAntes) { sp.Children.Add(g); sp.Children.Add(t); }
                else { sp.Children.Add(t); sp.Children.Add(g); }
                var b = Ui.Botao(sp, null, acao);
                b.Padding = new Thickness(10, 4, 10, 5);
                b.CornerRadius = new CornerRadius(5);
                b.VerticalAlignment = VerticalAlignment.Center;
                b.SetResourceReference(Border.BackgroundProperty, "Cor.Hover");
                b.MouseLeave += delegate { b.SetResourceReference(Border.BackgroundProperty, "Cor.Hover"); };
                b.MouseEnter += delegate { b.SetResourceReference(Border.BackgroundProperty, "Cor.Ativo"); };
                DockPanel.SetDock(b, Dock.Right);
                dp.Children.Add(b);
            }
            var tt = Ui.Texto(titulo, 14.5, "Cor.Texto");
            tt.FontWeight = FontWeights.SemiBold;
            tt.VerticalAlignment = VerticalAlignment.Center;
            dp.Children.Add(tt);
            return dp;
        }

        private FrameworkElement CriarInicio()
        {
            var dp = new DockPanel();
            dp.Children.Add(Cabecalho("Fixados", "Todos os apps", "", false, MostrarTodos));
            fixados = new WrapPanel();
            fixados.Margin = new Thickness(-4, 8, -4, 0);
            fixados.Height = 3 * 86;
            DockPanel.SetDock(fixados, Dock.Top);
            dp.Children.Add(fixados);
            var cab = Cabecalho("Recentes", null, null, false, null);
            ((FrameworkElement)cab).Margin = new Thickness(0, 12, 0, 0);
            dp.Children.Add(cab);
            recentes = new UniformGrid();
            recentes.Columns = 2;
            recentes.VerticalAlignment = VerticalAlignment.Top;
            recentes.Margin = new Thickness(-4, 6, -4, 0);
            dp.Children.Add(recentes);
            return dp;
        }

        private FrameworkElement CriarTodos()
        {
            var dp = new DockPanel();
            dp.Children.Add(Cabecalho("Todos os apps", "Voltar", "", true, delegate { MostrarVista(vistaInicio); }));
            rolagemTodos = new ScrollViewer();
            rolagemTodos.Margin = new Thickness(0, 8, 0, 0);
            rolagemTodos.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            rolagemTodos.Focusable = false;
            listaTodos = new StackPanel();
            listaTodos.Margin = new Thickness(0, 0, 10, 0);
            rolagemTodos.Content = listaTodos;
            dp.Children.Add(rolagemTodos);
            return dp;
        }

        private FrameworkElement CriarResultados()
        {
            rolagemBusca = new ScrollViewer();
            rolagemBusca.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            rolagemBusca.Focusable = false;
            listaBusca = new StackPanel();
            listaBusca.Margin = new Thickness(0, 0, 10, 0);
            rolagemBusca.Content = listaBusca;
            return rolagemBusca;
        }

        private void MostrarVista(FrameworkElement v)
        {
            foreach (var x in new[] { vistaInicio, vistaTodos, vistaBusca })
                x.Visibility = x == v ? Visibility.Visible : Visibility.Collapsed;
            vistaAtual = v;
        }

        private void MostrarTodos()
        {
            if (!todosMontado) MontarTodos();
            rolagemTodos.ScrollToTop();
            MostrarVista(vistaTodos);
        }

        // ------------------------------------------------------------ linhas e blocos

        private Linha NovaLinha(FrameworkElement icone, string titulo, string sub, Action abrir, Action<FrameworkElement> menu, bool realce)
        {
            var l = new Linha();
            l.Abrir = abrir;
            var b = new Border();
            b.Height = sub != null ? 50 : 40;
            b.CornerRadius = new CornerRadius(8);
            b.Padding = new Thickness(10, 0, 10, 0);
            b.Cursor = Cursors.Hand;
            b.Background = Brushes.Transparent;
            if (realce) Ui.Realce(b);

            var dp = new DockPanel();
            icone.VerticalAlignment = VerticalAlignment.Center;
            icone.Margin = new Thickness(0, 0, 12, 0);
            DockPanel.SetDock(icone, Dock.Left);
            dp.Children.Add(icone);
            var textos = new StackPanel();
            textos.VerticalAlignment = VerticalAlignment.Center;
            textos.Children.Add(Ui.Texto(titulo, 13, "Cor.Texto"));
            if (sub != null)
            {
                var s = Ui.Texto(sub, 11, "Cor.TextoSuave");
                s.Margin = new Thickness(0, 1, 0, 0);
                textos.Children.Add(s);
            }
            dp.Children.Add(textos);
            b.Child = dp;
            b.MouseLeftButtonUp += delegate (object o, MouseButtonEventArgs e) { e.Handled = true; abrir(); };
            if (menu != null) b.MouseRightButtonUp += delegate (object o, MouseButtonEventArgs e) { e.Handled = true; menu(b); };
            l.Visual = b;
            return l;
        }

        private Image IconeDe(string caminho, double tam, string nome, string reserva)
        {
            var img = Ui.NovaImagem(tam);
            Ui.CarregarIcone(img, caminho, tam, nome, reserva);
            return img;
        }

        private FrameworkElement Bloco(AppInfo a)
        {
            var b = new Border();
            b.Width = 98;
            b.Height = 82;
            b.Margin = new Thickness(0, 0, 0, 4);
            b.CornerRadius = new CornerRadius(8);
            b.Cursor = Cursors.Hand;
            b.ToolTip = a.Nome;
            Ui.Realce(b);
            var sp = new StackPanel();
            sp.VerticalAlignment = VerticalAlignment.Center;
            var img = IconeDe(a.CaminhoIcone, 34, a.Nome, a.Alvo);
            img.Margin = new Thickness(0, 0, 0, 8);
            sp.Children.Add(img);
            var t = Ui.Texto(a.Nome, 11.5, "Cor.Texto");
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.MaxWidth = 90;
            sp.Children.Add(t);
            b.Child = sp;
            b.MouseLeftButtonUp += delegate (object o, MouseButtonEventArgs e) { e.Handled = true; AbrirApp(a); };
            b.MouseRightButtonUp += delegate (object o, MouseButtonEventArgs e) { e.Handled = true; MenuApp(a, b); };
            return b;
        }

        private void AbrirApp(AppInfo a)
        {
            Esconder();
            if (ctl != null) ctl.AbrirApp(a);
            else a.Abrir();
        }

        private void MenuApp(AppInfo a, FrameworkElement alvo)
        {
            if (ctl == null) return;
            var cm = new ContextMenu();
            cm.Items.Add(Ui.Item("Abrir", delegate { AbrirApp(a); }));
            cm.Items.Add(new Separator());
            bool noMenu = Config.Menu.Contains("app:" + a.Id);
            cm.Items.Add(Ui.Item(noMenu ? "Desafixar do Iniciar" : "Fixar no Iniciar", delegate { ctl.AlternarFixoMenu(a); }));
            if (noMenu && Config.Menu.IndexOf("app:" + a.Id) > 0)
                cm.Items.Add(Ui.Item("Mover para o início", delegate { ctl.MoverNoMenuParaInicio(a); }));
            bool naDock = Config.Dock.Contains("app:" + a.Id);
            cm.Items.Add(Ui.Item(naDock ? "Desafixar da dock" : "Fixar na dock", delegate { ctl.AlternarFixoDock("app:" + a.Id); }));
            if (!string.IsNullOrEmpty(a.Alvo) && File.Exists(a.Alvo))
            {
                cm.Items.Add(new Separator());
                cm.Items.Add(Ui.Item("Abrir local do arquivo", delegate { Esconder(); AbrirLocal(a.Alvo); }));
            }
            Ui.AbrirMenu(cm, alvo);
        }

        private static void AbrirLocal(string caminho)
        {
            Catalogo.Executar("explorer.exe", "/select,\"" + caminho + "\"");
        }

        public void AtualizarFixados()
        {
            fixados.Children.Clear();
            int n = 0;
            foreach (string chave in Config.Menu)
            {
                if (!chave.StartsWith("app:")) continue;
                var a = estado.AppPorId(chave.Substring(4));
                if (a == null) continue;
                fixados.Children.Add(Bloco(a));
                if (++n >= MAX_FIXADOS) break;
            }
            if (n == 0)
            {
                var t = Ui.Texto("Clique com o botão direito num app em \"Todos os apps\" para fixá-lo aqui.", 12, "Cor.TextoSuave");
                t.Margin = new Thickness(8, 20, 8, 0);
                t.TextWrapping = TextWrapping.Wrap;
                fixados.Children.Add(t);
            }
        }

        public void AtualizarRecentes()
        {
            recentes.Children.Clear();
            var lista = RecentesFixos ?? Catalogo.Recentes(6);
            foreach (string arq in lista.Take(6))
            {
                string nome = arq.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)
                    ? System.IO.Path.GetFileNameWithoutExtension(arq)
                    : System.IO.Path.GetFileName(arq);
                string quando = Quando(File.Exists(arq) ? File.GetLastWriteTime(arq) : DateTime.Now);
                string alvo = arq;
                var l = NovaLinha(IconeDe(arq, 28, nome, null), nome, quando,
                    delegate { Esconder(); Catalogo.Executar(alvo, null); }, null, true);
                recentes.Children.Add(l.Visual);
            }
            if (lista.Count == 0)
            {
                var t = Ui.Texto("Os arquivos que você abrir vão aparecer aqui.", 12, "Cor.TextoSuave");
                t.Margin = new Thickness(8, 10, 0, 0);
                recentes.Children.Add(t);
            }
        }

        private static string Quando(DateTime d)
        {
            var dif = DateTime.Now - d;
            if (dif.TotalMinutes < 1) return "Agora mesmo";
            if (dif.TotalMinutes < 60) return "Há " + (int)dif.TotalMinutes + " min";
            if (d.Date == DateTime.Today) return "Hoje, " + d.ToString("HH:mm");
            if (d.Date == DateTime.Today.AddDays(-1)) return "Ontem, " + d.ToString("HH:mm");
            return d.ToString("dd/MM/yyyy");
        }

        private static string LetraDe(string nome)
        {
            string n = Catalogo.Normalizar(nome);
            char c = n.Length > 0 ? char.ToUpperInvariant(n[0]) : '#';
            return char.IsLetter(c) ? c.ToString() : "#";
        }

        private void MontarTodos()
        {
            listaTodos.Children.Clear();
            string letra = null;
            foreach (var a in estado.Apps)
            {
                string l = LetraDe(a.Nome);
                if (l != letra)
                {
                    letra = l;
                    var t = Ui.Texto(l, 13, "Cor.Destaque");
                    t.FontWeight = FontWeights.Bold;
                    t.Margin = new Thickness(10, 12, 0, 4);
                    listaTodos.Children.Add(t);
                }
                var app = a;
                listaTodos.Children.Add(NovaLinha(IconeDe(a.CaminhoIcone, 24, a.Nome, a.Alvo), a.Nome, null,
                    delegate { AbrirApp(app); }, delegate (FrameworkElement el) { MenuApp(app, el); }, true).Visual);
            }
            todosMontado = true;
        }

        public void AoCarregarApps()
        {
            AtualizarFixados();
            todosMontado = false;
            if (vistaAtual == vistaTodos) MostrarTodos();
        }

        // ------------------------------------------------------------ busca

        private void AoDigitar()
        {
            string t = busca.Text;
            dica.Visibility = t.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            geracao++;
            atrasoArquivos.Stop();
            if (t.Trim().Length == 0)
            {
                MostrarVista(vistaAnterior ?? vistaInicio);
                return;
            }
            if (vistaAtual != vistaBusca) vistaAnterior = vistaAtual;
            MostrarVista(vistaBusca);

            resultados.Clear();
            listaBusca.Children.Clear();
            var apps = Catalogo.BuscarApps(estado.Apps, t, 7);
            if (apps.Count > 0)
            {
                listaBusca.Children.Add(Secao("Apps"));
                foreach (var a in apps)
                {
                    var app = a;
                    AdicionarResultado(listaBusca, NovaLinha(IconeDe(a.CaminhoIcone, 26, a.Nome, a.Alvo), a.Nome, "App",
                        delegate { AbrirApp(app); }, delegate (FrameworkElement el) { MenuApp(app, el); }, false));
                }
            }
            secaoArquivos = new StackPanel();
            listaBusca.Children.Add(secaoArquivos);

            listaBusca.Children.Add(Secao("Web"));
            string termo = t.Trim();
            var lupa = Ui.Glifo("", 20);
            lupa.Width = 26;
            lupa.SetResourceReference(TextBlock.ForegroundProperty, "Cor.Destaque");
            AdicionarResultado(listaBusca, NovaLinha(lupa, "Pesquisar “" + termo + "” na web", "Abre no navegador",
                delegate { Esconder(); Catalogo.Executar("https://www.google.com/search?q=" + Uri.EscapeDataString(termo), null); }, null, false));

            selecionado = 0;
            Realcar();
            rolagemBusca.ScrollToTop();
            atrasoArquivos.Start();
        }

        private FrameworkElement Secao(string nome)
        {
            var t = Ui.Texto(nome, 12.5, "Cor.Destaque");
            t.FontWeight = FontWeights.SemiBold;
            t.Margin = new Thickness(10, 10, 0, 4);
            return t;
        }

        private void AdicionarResultado(Panel onde, Linha l)
        {
            onde.Children.Add(l.Visual);
            resultados.Add(l);
            l.Visual.MouseEnter += delegate
            {
                selecionado = resultados.IndexOf(l);
                Realcar();
            };
        }

        private void BuscarArquivos()
        {
            int g = geracao;
            string termo = busca.Text.Trim();
            if (termo.Length < 2) return;
            Task.Factory.StartNew(() => Catalogo.BuscarArquivos(termo, 8)).ContinueWith(tarefa =>
            {
                if (g != geracao || tarefa.IsFaulted || tarefa.Result.Count == 0) return;
                var atual = selecionado >= 0 && selecionado < resultados.Count ? resultados[selecionado] : null;
                secaoArquivos.Children.Add(Secao("Arquivos"));
                int pos = resultados.Count - 1; // antes da linha "Pesquisar na web"
                var novas = new List<Linha>();
                foreach (string f in tarefa.Result)
                {
                    string arq = f;
                    string nome = System.IO.Path.GetFileName(f);
                    var l = NovaLinha(IconeDe(f, 26, nome, null), nome, System.IO.Path.GetDirectoryName(f),
                        delegate { Esconder(); Catalogo.Executar(arq, null); },
                        delegate (FrameworkElement el)
                        {
                            var cm = new ContextMenu();
                            cm.Items.Add(Ui.Item("Abrir", delegate { Esconder(); Catalogo.Executar(arq, null); }));
                            cm.Items.Add(Ui.Item("Abrir local do arquivo", delegate { Esconder(); AbrirLocal(arq); }));
                            Ui.AbrirMenu(cm, el);
                        }, false);
                    secaoArquivos.Children.Add(l.Visual);
                    novas.Add(l);
                    var linha = l;
                    l.Visual.MouseEnter += delegate { selecionado = resultados.IndexOf(linha); Realcar(); };
                }
                resultados.InsertRange(pos, novas);
                selecionado = atual != null ? resultados.IndexOf(atual) : 0;
                Realcar();
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void Realcar()
        {
            for (int i = 0; i < resultados.Count; i++)
            {
                if (i == selecionado) resultados[i].Visual.SetResourceReference(Border.BackgroundProperty, "Cor.Ativo");
                else resultados[i].Visual.Background = Brushes.Transparent;
            }
        }

        private void AoTeclar(object sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.Escape:
                    if (busca.Text.Length > 0) busca.Text = "";
                    else if (vistaAtual == vistaTodos) MostrarVista(vistaInicio);
                    else Esconder();
                    e.Handled = true;
                    break;
                case Key.Down:
                case Key.Up:
                    if (vistaAtual == vistaBusca && resultados.Count > 0)
                    {
                        selecionado = Math.Max(0, Math.Min(resultados.Count - 1, selecionado + (e.Key == Key.Down ? 1 : -1)));
                        Realcar();
                        resultados[selecionado].Visual.BringIntoView();
                        e.Handled = true;
                    }
                    break;
                case Key.Enter:
                    if (vistaAtual == vistaBusca && selecionado >= 0 && selecionado < resultados.Count)
                    {
                        resultados[selecionado].Abrir();
                        e.Handled = true;
                    }
                    break;
            }
        }

        // ------------------------------------------------------------ abrir / fechar

        public void Abrir(System.Windows.Forms.Screen tela)
        {
            double esc = Ui.Escala;
            var area = BarraWindows.Escondida ? tela.Bounds : tela.WorkingArea;
            busca.Text = "";
            vistaAnterior = null;
            MostrarVista(vistaInicio);
            AtualizarRecentes();

            double baseY = area.Bottom / esc - (PainelDock.ALTURA_FUNDO + PainelDock.MARGEM_BAIXO + 10);
            Left = area.Left / esc + (area.Width / esc - Width) / 2;
            Top = baseY - ALTURA - SOMBRA;
            externo.Opacity = 0;
            Show();
            Activate();
            if (hwnd != IntPtr.Zero) Nativo.TrazerParaFrente(hwnd);
            busca.Focus();
            Keyboard.Focus(busca);

            var dur = TimeSpan.FromMilliseconds(170);
            var suave = new CubicEase();
            suave.EasingMode = EasingMode.EaseOut;
            var a1 = new DoubleAnimation(36, 0, dur);
            a1.EasingFunction = suave;
            var a2 = new DoubleAnimation(0, 1, dur);
            deslize.BeginAnimation(TranslateTransform.YProperty, a1);
            externo.BeginAnimation(OpacityProperty, a2);
        }

        public void Esconder()
        {
            if (!IsVisible) return;
            atrasoArquivos.Stop();
            Hide();
        }

        public void Pesquisar(string texto)
        {
            busca.Text = texto;
        }

        // Modo --previa: devolve o conteúdo do menu para ser desenhado fora da janela.
        public FrameworkElement DesanexarConteudo()
        {
            AtualizarFixados();
            AtualizarRecentes();
            Content = null;
            externo.Margin = new Thickness(0);
            return externo;
        }
    }
}
