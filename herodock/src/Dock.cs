// A dock: fundo de vidro fumê com a textura do herói, ícones com zoom estilo macOS,
// indicador de app aberto/em foco/pedindo atenção, botão Iniciar, bandeja e relógio.
// Uma JanelaDock por monitor; o desenho fica no PainelDock (reaproveitado no modo --previa).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace HeroDock
{
    internal class SlotDock
    {
        public string Tipo;          // iniciar, app, sep, bandeja
        public ItemDock Item;
        public FrameworkElement Visual;
        public Image Icone;
        public Border Indicador;
        public double LarguraBase;
        public double Escala = 1;
        public double CentroBase;
        public DateTime SaltoInicio = DateTime.MinValue;
        public bool Zoom { get { return Tipo == "iniciar" || Tipo == "app"; } }
    }

    internal class PainelDock : Canvas
    {
        public const double TAM = 48;            // ícone sem zoom (DIP)
        public const double PASSO = 60;          // espaço de cada ícone
        public const double ZOOM = 1.6;          // aumento máximo sob o mouse
        public const double ALCANCE = 150;       // distância em que o zoom ainda age
        public const double ALTURA_FUNDO = 66;
        public const double MARGEM_BAIXO = 8;
        public const double PAD = 10;
        public const double ALTURA = 170;        // altura da janela (espaço para o zoom e o nome)
        private const double DURACAO_SALTO = 2.4;

        private readonly Controlador ctl;
        private readonly JanelaDock janela;
        private readonly Border zona, fundo, rotulo;
        private readonly TextBlock rotuloTexto;
        private readonly List<SlotDock> slots = new List<SlotDock>();
        private readonly Dictionary<string, SlotDock> porChave = new Dictionary<string, SlotDock>(StringComparer.OrdinalIgnoreCase);
        private readonly SlotDock slotIniciar, slotBandeja;
        private readonly SlotDock slotSep1, slotSep2;
        private TextBlock hora, data, rede, bateria;
        private readonly CultureInfo ptBR = new CultureInfo("pt-BR");
        private DispatcherTimer relogio;
        private int contaRede;

        private bool hover;
        private double mouseX;
        private SlotDock slotHover;
        private bool inscrito;
        public double LarguraJanela = 1200;
        public bool SemRotulo; // modo --previa com o menu aberto

        public PainelDock(Controlador ctl, JanelaDock janela)
        {
            this.ctl = ctl;
            this.janela = janela;
            Height = ALTURA;
            ClipToBounds = false;

            // Zona quase invisível (alfa 1) que mantém o mouse "dentro" da dock enquanto o zoom está ativo.
            zona = new Border();
            zona.Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
            zona.Visibility = Visibility.Collapsed;
            Children.Add(zona);

            fundo = new Border();
            fundo.Height = ALTURA_FUNDO;
            fundo.CornerRadius = new CornerRadius(20);
            fundo.BorderThickness = new Thickness(1.5);
            fundo.SetResourceReference(Border.BackgroundProperty, "Dock.Fundo");
            fundo.SetResourceReference(Border.BorderBrushProperty, "Borda");
            var sombra = new DropShadowEffect();
            sombra.BlurRadius = 22;
            sombra.ShadowDepth = 3;
            sombra.Direction = 270;
            sombra.Opacity = 0.55;
            sombra.Color = Colors.Black;
            fundo.Effect = sombra;
            var camadas = new Grid();
            var textura = new Border();
            textura.CornerRadius = new CornerRadius(19);
            textura.SetResourceReference(Border.BackgroundProperty, "Dock.Textura");
            var brilho = new Border();
            brilho.CornerRadius = new CornerRadius(19);
            brilho.SetResourceReference(Border.BackgroundProperty, "Dock.Brilho");
            camadas.Children.Add(textura);
            camadas.Children.Add(brilho);
            fundo.Child = camadas;
            fundo.MouseRightButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                if (ctl != null) ctl.MenuDaDock(fundo);
            };
            Children.Add(fundo);

            slotIniciar = CriarSlotIniciar();
            slotBandeja = CriarSlotBandeja();
            slotSep1 = SlotSeparador(NovoSeparador());
            slotSep2 = SlotSeparador(NovoSeparador());

            rotulo = new Border();
            rotulo.CornerRadius = new CornerRadius(7);
            rotulo.Padding = new Thickness(10, 4, 10, 5);
            rotulo.BorderThickness = new Thickness(1);
            rotulo.SetResourceReference(Border.BackgroundProperty, "Previa.Fundo");
            rotulo.SetResourceReference(Border.BorderBrushProperty, "Borda");
            rotulo.IsHitTestVisible = false;
            rotulo.Visibility = Visibility.Collapsed;
            rotuloTexto = Ui.Texto("", 12.5, "Cor.Texto");
            rotulo.Child = rotuloTexto;

            MouseMove += delegate (object s, MouseEventArgs e)
            {
                mouseX = e.GetPosition(this).X;
                if (!hover)
                {
                    hover = true;
                    zona.Visibility = Visibility.Visible;
                }
                Animar();
            };
            MouseLeave += delegate
            {
                hover = false;
                zona.Visibility = Visibility.Collapsed;
                DefinirHover(null);
                Animar();
            };

            Reconstruir(new List<ItemDock>());
            Loaded += delegate { IniciarRelogio(); };
            Unloaded += delegate { if (relogio != null) relogio.Stop(); };
        }

        // ------------------------------------------------------------ slots

        private SlotDock CriarSlotIniciar()
        {
            var s = new SlotDock();
            s.Tipo = "iniciar";
            s.LarguraBase = PASSO;
            s.Icone = Ui.NovaImagem(TAM);
            s.Icone.SetResourceReference(Image.SourceProperty, "Img.Iniciar");
            s.Icone.VerticalAlignment = VerticalAlignment.Top;
            var g = new Grid();
            g.Background = Brushes.Transparent;
            g.Children.Add(s.Icone);
            g.ToolTip = null;
            s.Visual = g;
            g.MouseEnter += delegate
            {
                s.Icone.SetResourceReference(Image.SourceProperty, "Img.IniciarHover");
                DefinirHover(s);
            };
            g.MouseLeave += delegate
            {
                s.Icone.SetResourceReference(Image.SourceProperty, "Img.Iniciar");
                if (slotHover == s) DefinirHover(null);
            };
            g.MouseLeftButtonUp += delegate (object o, MouseButtonEventArgs e)
            {
                e.Handled = true;
                if (ctl != null) ctl.AlternarMenu(janela);
            };
            g.MouseRightButtonUp += delegate (object o, MouseButtonEventArgs e)
            {
                e.Handled = true;
                if (ctl != null) ctl.MenuDaDock(g);
            };
            return s;
        }

        private SlotDock CriarSlotApp(ItemDock it)
        {
            var s = new SlotDock();
            s.Tipo = "app";
            s.Item = it;
            s.LarguraBase = PASSO;
            s.Icone = Ui.NovaImagem(TAM);
            s.Icone.VerticalAlignment = VerticalAlignment.Top;
            Ui.CarregarIcone(s.Icone, it.CaminhoIcone, TAM * ZOOM, it.Nome, it.App != null ? it.App.Alvo : null);
            var g = new Grid();
            g.Background = Brushes.Transparent;
            g.Children.Add(s.Icone);
            s.Visual = g;

            s.Indicador = new Border();
            s.Indicador.Height = 4;
            s.Indicador.CornerRadius = new CornerRadius(2);
            s.Indicador.IsHitTestVisible = false;

            g.MouseEnter += delegate
            {
                DefinirHover(s);
                if (ctl != null) ctl.AoEntrarItem(this, s.Item);
            };
            g.MouseLeave += delegate
            {
                if (slotHover == s) DefinirHover(null);
                if (ctl != null) ctl.AoSairItem(this, s.Item);
            };
            g.MouseLeftButtonUp += delegate (object o, MouseButtonEventArgs e)
            {
                e.Handled = true;
                if (ctl != null) ctl.ClicarItem(this, s.Item);
            };
            g.MouseRightButtonUp += delegate (object o, MouseButtonEventArgs e)
            {
                e.Handled = true;
                if (ctl != null) ctl.MenuDoItem(this, s.Item, g);
            };
            g.MouseDown += delegate (object o, MouseButtonEventArgs e)
            {
                if (e.ChangedButton != MouseButton.Middle) return;
                e.Handled = true;
                if (ctl != null) ctl.NovaJanela(this, s.Item);
            };
            return s;
        }

        private Border NovoSeparador()
        {
            var b = new Border();
            b.Width = 1.5;
            b.Height = 34;
            b.Opacity = 0.35;
            b.IsHitTestVisible = false;
            b.SetResourceReference(Border.BackgroundProperty, "Cor.TextoSuave");
            return b;
        }

        private SlotDock CriarSlotBandeja()
        {
            var s = new SlotDock();
            s.Tipo = "bandeja";
            var painel = new StackPanel();
            painel.Orientation = Orientation.Horizontal;
            painel.VerticalAlignment = VerticalAlignment.Center;

            // Rede / volume / bateria -> configurações rápidas (Win+A)
            var icones = new StackPanel();
            icones.Orientation = Orientation.Horizontal;
            icones.Margin = new Thickness(10, 0, 10, 0);
            rede = Ui.Glifo("", 15);
            var volume = Ui.Glifo("", 15);
            volume.Margin = new Thickness(12, 0, 0, 0);
            bateria = Ui.Glifo("", 15);
            bateria.Margin = new Thickness(12, 0, 0, 0);
            bateria.Visibility = Visibility.Collapsed;
            icones.Children.Add(rede);
            icones.Children.Add(volume);
            icones.Children.Add(bateria);
            var rapidas = Ui.Botao(icones, "Configurações rápidas", delegate { if (ctl != null) ctl.ConfiguracoesRapidas(); });
            rapidas.Height = 44;
            rapidas.CornerRadius = new CornerRadius(10);
            painel.Children.Add(rapidas);

            // Relógio -> central de notificações e calendário (Win+N)
            var pilha = new StackPanel();
            pilha.Margin = new Thickness(10, 0, 10, 0);
            pilha.VerticalAlignment = VerticalAlignment.Center;
            hora = Ui.Texto("00:00", 17, "Cor.Texto");
            hora.HorizontalAlignment = HorizontalAlignment.Right;
            hora.SetResourceReference(TextBlock.FontFamilyProperty, "Fonte.Relogio");
            hora.SetResourceReference(TextBlock.FontWeightProperty, "Fonte.Relogio.Peso");
            hora.SetResourceReference(TextBlock.FontStyleProperty, "Fonte.Relogio.Estilo");
            data = Ui.Texto("", 11.5, "Cor.TextoSuave");
            data.HorizontalAlignment = HorizontalAlignment.Right;
            data.Margin = new Thickness(0, -2, 0, 0);
            pilha.Children.Add(hora);
            pilha.Children.Add(data);
            var botaoRelogio = Ui.Botao(pilha, null, delegate { if (ctl != null) ctl.Notificacoes(); });
            botaoRelogio.Height = 50;
            botaoRelogio.CornerRadius = new CornerRadius(10);
            botaoRelogio.MinWidth = 64;
            painel.Children.Add(botaoRelogio);

            s.Visual = painel;
            painel.SizeChanged += delegate { Passo(); };   // ex.: a fonte do relógio mudou com o tema
            AtualizarRelogio();
            AtualizarRede();
            return s;
        }

        private void IniciarRelogio()
        {
            if (relogio == null)
            {
                relogio = new DispatcherTimer();
                relogio.Interval = TimeSpan.FromSeconds(1);
                relogio.Tick += delegate
                {
                    AtualizarRelogio();
                    if (++contaRede % 15 == 0) AtualizarRede();
                };
            }
            relogio.Start();
        }

        private void AtualizarRelogio()
        {
            var agora = DateTime.Now;
            hora.Text = agora.ToString("HH:mm", ptBR);
            data.Text = agora.ToString("ddd, dd/MM", ptBR).Replace(".", "");
            hora.ToolTip = agora.ToString("dddd, d 'de' MMMM 'de' yyyy", ptBR);
        }

        private void AtualizarRede()
        {
            try
            {
                bool wifi = false, cabo = false;
                foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (n.OperationalStatus != OperationalStatus.Up) continue;
                    if (n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) wifi = true;
                    else if (n.NetworkInterfaceType == NetworkInterfaceType.Ethernet || n.NetworkInterfaceType == NetworkInterfaceType.GigabitEthernet) cabo = true;
                }
                rede.Text = wifi ? "" : (cabo ? "" : "");
                rede.Opacity = (wifi || cabo) ? 1 : 0.5;

                var energia = System.Windows.Forms.SystemInformation.PowerStatus;
                if ((energia.BatteryChargeStatus & System.Windows.Forms.BatteryChargeStatus.NoSystemBattery) != 0)
                {
                    bateria.Visibility = Visibility.Collapsed;
                }
                else
                {
                    int nivel = (int)Math.Round(Math.Max(0, Math.Min(1, energia.BatteryLifePercent)) * 10);
                    bateria.Text = nivel >= 10 ? "" : ((char)(0xE850 + nivel)).ToString();
                    bateria.ToolTip = (int)(energia.BatteryLifePercent * 100) + "%";
                    bateria.Visibility = Visibility.Visible;
                }
            }
            catch { }
        }

        // ------------------------------------------------------------ itens

        // Recebe a lista do Estado e monta: Iniciar | fixados | abertos | bandeja.
        public void Reconstruir(List<ItemDock> itens)
        {
            var novos = new List<SlotDock>();
            novos.Add(slotIniciar);
            var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool temFixado = false, temSolto = false;
            foreach (var it in itens)
            {
                if (it.Fixado) temFixado = true; else temSolto = true;
            }

            bool sepPosto = false;
            foreach (var it in itens)
            {
                if (!it.Fixado && temFixado && !sepPosto)
                {
                    novos.Add(slotSep1);
                    sepPosto = true;
                }
                SlotDock s;
                if (!porChave.TryGetValue(it.Chave, out s))
                {
                    s = CriarSlotApp(it);
                    porChave[it.Chave] = s;
                }
                else if (!string.Equals(s.Item.CaminhoIcone, it.CaminhoIcone, StringComparison.OrdinalIgnoreCase))
                {
                    Ui.CarregarIcone(s.Icone, it.CaminhoIcone, TAM * ZOOM, it.Nome, it.App != null ? it.App.Alvo : null);
                }
                s.Item = it;
                vistos.Add(it.Chave);
                AtualizarIndicador(s);
                if (it.Rodando && s.SaltoInicio != DateTime.MinValue) s.SaltoInicio = DateTime.MinValue;
                novos.Add(s);
            }
            if (temFixado || temSolto) novos.Add(slotSep2);
            novos.Add(slotBandeja);

            foreach (var chave in porChave.Keys.Where(k => !vistos.Contains(k)).ToList())
            {
                if (slotHover == porChave[chave]) DefinirHover(null);
                porChave.Remove(chave);
            }

            if (slotHover != null && slotHover.Item != null) DefinirHover(slotHover); // atualiza o nome (nº de janelas)
            if (novos.SequenceEqual(slots))
            {
                Passo();
                return;
            }

            // Reorganiza os filhos do Canvas: zona, fundo, separadores/itens, indicadores, rótulo.
            slotBandeja.Visual.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            slotBandeja.LarguraBase = slotBandeja.Visual.DesiredSize.Width + 6;

            slots.Clear();
            slots.AddRange(novos);
            Children.Clear();
            Children.Add(zona);
            Children.Add(fundo);
            foreach (var s in slots) Children.Add(s.Visual);
            foreach (var s in slots)
            {
                if (s.Indicador != null) Children.Add(s.Indicador);
            }
            Children.Add(rotulo);
            Passo();
        }

        private SlotDock SlotSeparador(Border b)
        {
            var s = new SlotDock();
            s.Tipo = "sep";
            s.Visual = b;
            s.LarguraBase = 14;
            return s;
        }

        private void AtualizarIndicador(SlotDock s)
        {
            var it = s.Item;
            if (!it.Rodando)
            {
                s.Indicador.Visibility = Visibility.Collapsed;
                return;
            }
            s.Indicador.Visibility = Visibility.Visible;
            s.Indicador.Width = it.Ativo ? 16 : (it.Atencao ? 10 : 6);
            s.Indicador.SetResourceReference(Border.BackgroundProperty,
                it.Atencao ? "Cor.Alerta" : (it.Ativo ? "Cor.IndicadorAtivo" : "Cor.Indicador"));
        }

        private void DefinirHover(SlotDock s)
        {
            slotHover = s;
            if (s == null)
            {
                rotulo.Visibility = Visibility.Collapsed;
                return;
            }
            bool menuAberto = ctl != null && ctl.Menu != null && ctl.Menu.IsVisible;
            if (SemRotulo || menuAberto)
            {
                rotulo.Visibility = Visibility.Collapsed;
                Animar();
                return;
            }
            string nome = s.Tipo == "iniciar" ? "Iniciar" : s.Item.Nome;
            if (s.Item != null && s.Item.Janelas.Count > 1) nome += "  (" + s.Item.Janelas.Count + ")";
            rotuloTexto.Text = nome;
            rotulo.Visibility = Visibility.Visible;
            Animar();
        }

        public void Saltar(ItemDock it)
        {
            SlotDock s;
            if (porChave.TryGetValue(it.Chave, out s))
            {
                s.SaltoInicio = DateTime.Now;
                Animar();
            }
        }

        // ------------------------------------------------------------ animação

        private void Animar()
        {
            if (inscrito) return;
            inscrito = true;
            CompositionTarget.Rendering += AoRenderizar;
        }

        private void AoRenderizar(object sender, EventArgs e)
        {
            if (!Passo())
            {
                CompositionTarget.Rendering -= AoRenderizar;
                inscrito = false;
            }
        }

        // Um quadro da animação. Devolve true enquanto ainda há movimento.
        public bool Passo()
        {
            if (slotBandeja.Visual.DesiredSize.Width > 0) slotBandeja.LarguraBase = slotBandeja.Visual.DesiredSize.Width + 6;
            double totalBase = PAD * 2;
            foreach (var s in slots) totalBase += s.LarguraBase;
            double x = (LarguraJanela - totalBase) / 2 + PAD;
            foreach (var s in slots)
            {
                s.CentroBase = x + s.LarguraBase / 2;
                x += s.LarguraBase;
            }

            bool mexendo = false;
            foreach (var s in slots)
            {
                if (!s.Zoom) continue;
                double alvo = 1;
                if (hover)
                {
                    double d = Math.Abs(mouseX - s.CentroBase);
                    if (d < ALCANCE) alvo = 1 + (ZOOM - 1) * (Math.Cos(Math.PI * d / ALCANCE) + 1) / 2;
                }
                s.Escala += (alvo - s.Escala) * 0.3;
                if (Math.Abs(alvo - s.Escala) < 0.002) s.Escala = alvo;
                else mexendo = true;
            }

            double total = PAD * 2;
            foreach (var s in slots) total += s.Zoom ? s.LarguraBase * s.Escala : s.LarguraBase;
            double esquerda = Math.Round((LarguraJanela - total) / 2);
            double baseFundo = ALTURA - MARGEM_BAIXO;
            double topoFundo = baseFundo - ALTURA_FUNDO;
            double pisoIcone = topoFundo + (ALTURA_FUNDO + TAM) / 2 - 3;

            SetLeft(fundo, esquerda);
            SetTop(fundo, topoFundo);
            fundo.Width = total;

            var agora = DateTime.Now;
            double cx = esquerda + PAD;
            foreach (var s in slots)
            {
                double w = s.Zoom ? s.LarguraBase * s.Escala : s.LarguraBase;
                if (s.Zoom)
                {
                    double tam = TAM * s.Escala;
                    double salto = 0;
                    if (s.SaltoInicio != DateTime.MinValue)
                    {
                        double t = (agora - s.SaltoInicio).TotalSeconds;
                        if (t >= DURACAO_SALTO) s.SaltoInicio = DateTime.MinValue;
                        else
                        {
                            salto = 16 * Math.Abs(Math.Sin(t * Math.PI * 1.6)) * (1 - t / DURACAO_SALTO);
                            mexendo = true;
                        }
                    }
                    s.Icone.Width = tam;
                    s.Icone.Height = tam;
                    s.Visual.Width = w;
                    s.Visual.Height = baseFundo - (pisoIcone - tam);
                    SetLeft(s.Visual, cx);
                    SetTop(s.Visual, pisoIcone - tam - salto);
                    if (s.Indicador != null)
                    {
                        SetLeft(s.Indicador, cx + w / 2 - s.Indicador.Width / 2);
                        SetTop(s.Indicador, baseFundo - 8);
                    }
                    if (s == slotHover)
                    {
                        rotulo.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                        var r = rotulo.DesiredSize;
                        SetLeft(rotulo, Math.Round(cx + w / 2 - r.Width / 2));
                        SetTop(rotulo, Math.Round(pisoIcone - tam - salto - r.Height - 10));
                    }
                }
                else if (s.Tipo == "sep")
                {
                    SetLeft(s.Visual, Math.Round(cx + w / 2 - 0.75));
                    SetTop(s.Visual, topoFundo + (ALTURA_FUNDO - 34) / 2);
                }
                else
                {
                    var d = s.Visual.DesiredSize;
                    SetLeft(s.Visual, cx + 3);
                    SetTop(s.Visual, Math.Round(topoFundo + (ALTURA_FUNDO - d.Height) / 2));
                }
                cx += w;
            }

            if (hover)
            {
                double topoZona = pisoIcone - TAM * ZOOM - 56;
                SetLeft(zona, esquerda - 30);
                SetTop(zona, topoZona);
                zona.Width = total + 60;
                zona.Height = ALTURA - topoZona;
            }
            return mexendo || hover;
        }

        // Modo --previa: simula o mouse parado sobre o ícone de índice dado e termina a animação.
        public void SimularMouse(int indiceApp)
        {
            Passo();
            var apps = slots.Where(s => s.Tipo == "app").ToList();
            if (apps.Count == 0) return;
            var alvo = apps[Math.Min(indiceApp, apps.Count - 1)];
            hover = true;
            mouseX = alvo.CentroBase;
            DefinirHover(alvo);
            for (int i = 0; i < 80; i++) Passo();
            zona.Visibility = Visibility.Collapsed;
        }

        // ------------------------------------------------------------ posições na tela (pixels)

        public Rect RetanguloNaTela(ItemDock it)
        {
            SlotDock s;
            if (!porChave.TryGetValue(it.Chave, out s) || PresentationSource.FromVisual(s.Visual) == null) return Rect.Empty;
            var a = s.Visual.PointToScreen(new Point(0, 0));
            var b = s.Visual.PointToScreen(new Point(s.Visual.ActualWidth, s.Visual.ActualHeight));
            return new Rect(a, b);
        }

        public double TopoDoFundoNaTela()
        {
            if (PresentationSource.FromVisual(fundo) == null) return 0;
            return fundo.PointToScreen(new Point(0, 0)).Y;
        }

        public Rect FundoNaTela()
        {
            if (PresentationSource.FromVisual(fundo) == null) return Rect.Empty;
            return new Rect(fundo.PointToScreen(new Point(0, 0)), fundo.PointToScreen(new Point(fundo.ActualWidth, fundo.ActualHeight)));
        }
    }

    // Janela transparente, sempre no topo, que não rouba o foco, no pé de um monitor.
    internal class JanelaDock : Window
    {
        public readonly PainelDock Painel;
        public readonly System.Windows.Forms.Screen Tela;
        public IntPtr Hwnd;
        public bool OcultaPorTelaCheia;
        private readonly Controlador ctl;
        private ReservaEspaco reserva;

        private const int WM_MOUSEACTIVATE = 0x21;
        private const int MA_NOACTIVATE = 3;
        private const int ABN_FULLSCREENAPP = 2;

        public JanelaDock(Controlador ctl, System.Windows.Forms.Screen tela)
        {
            this.ctl = ctl;
            Tela = tela;
            Title = "HeroDock";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            UseLayoutRounding = true;
            Painel = new PainelDock(ctl, this);
            Content = Painel;

            SourceInitialized += delegate
            {
                Hwnd = new WindowInteropHelper(this).Handle;
                Nativo.AdicionarEstiloEx(Hwnd, Nativo.WS_EX_NOACTIVATE | Nativo.WS_EX_TOOLWINDOW);
                HwndSource.FromHwnd(Hwnd).AddHook(Mensagem);
                AplicarReserva();
            };
            Closed += delegate { if (reserva != null) reserva.Remover(); };
            Posicionar();
        }

        private System.Drawing.Rectangle Area()
        {
            return BarraWindows.Escondida ? Tela.Bounds : Tela.WorkingArea;
        }

        public void Posicionar()
        {
            double esc = Ui.Escala;
            var r = Area();
            Left = r.Left / esc;
            Width = r.Width / esc;
            Height = PainelDock.ALTURA;
            Top = r.Bottom / esc - PainelDock.ALTURA;
            Painel.LarguraJanela = Width;
            Painel.Width = Width;
            Painel.Passo();
        }

        public void AplicarReserva()
        {
            if (Hwnd == IntPtr.Zero) return;
            if (Config.ReservarEspaco && BarraWindows.Escondida)
            {
                if (reserva == null) reserva = new ReservaEspaco(Hwnd, ctl.MensagemAppBar);
                var b = Tela.Bounds;
                var r = new Nativo.RECT();
                r.Left = b.Left;
                r.Top = b.Top;
                r.Right = b.Right;
                r.Bottom = b.Bottom;
                int px = (int)Math.Ceiling((PainelDock.ALTURA_FUNDO + PainelDock.MARGEM_BAIXO + 4) * Ui.Escala);
                reserva.Aplicar(r, px);
            }
            else if (reserva != null)
            {
                reserva.Remover();
                reserva = null;
            }
        }

        public void ReafirmarTopo()
        {
            if (Hwnd == IntPtr.Zero || !IsVisible) return;
            Nativo.SetWindowPos(Hwnd, Nativo.HWND_TOPMOST, 0, 0, 0, 0, Nativo.SWP_NOMOVE | Nativo.SWP_NOSIZE | Nativo.SWP_NOACTIVATE);
        }

        private IntPtr Mensagem(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_MOUSEACTIVATE)
            {
                handled = true;
                return new IntPtr(MA_NOACTIVATE);
            }
            if (ctl != null && msg == (int)ctl.MensagemAppBar && wParam.ToInt32() == ABN_FULLSCREENAPP)
            {
                ctl.AvisoTelaCheia(this, lParam != IntPtr.Zero);
            }
            return IntPtr.Zero;
        }
    }
}
