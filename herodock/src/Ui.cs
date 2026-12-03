// Peças de interface reaproveitadas pela dock, pela prévia e pelo menu Iniciar.
// Todas as cores vêm do tema por referência dinâmica (SetResourceReference).
using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace HeroDock
{
    internal static class Ui
    {
        [DllImport("user32.dll")] private static extern uint GetDpiForSystem();

        private static double escala;

        // Pixels por DIP (1.0 = 100%, 1.25 = 125%...). O app usa o DPI do sistema.
        public static double Escala
        {
            get
            {
                if (escala <= 0)
                {
                    try { escala = GetDpiForSystem() / 96.0; }
                    catch { escala = 1; }
                    if (escala <= 0) escala = 1;
                }
                return escala;
            }
        }

        // Tamanho em pixels para pedir um ícone que fique nítido no tamanho dado (em DIP).
        public static int PixelsIcone(double dip)
        {
            int px = (int)Math.Ceiling(dip * Escala);
            return Math.Max(32, ((px + 15) / 16) * 16);
        }

        public static readonly FontFamily FonteGlifos = new FontFamily("Segoe MDL2 Assets");
        public static readonly FontFamily FonteTexto = new FontFamily("Segoe UI");

        public static TextBlock Texto(string s, double tamanho, string corChave)
        {
            var t = new TextBlock();
            t.Text = s;
            t.FontFamily = FonteTexto;
            t.FontSize = tamanho;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            t.SetResourceReference(TextBlock.ForegroundProperty, corChave);
            return t;
        }

        public static TextBlock Glifo(string g, double tamanho)
        {
            var t = new TextBlock();
            t.Text = g;
            t.FontFamily = FonteGlifos;
            t.FontSize = tamanho;
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.VerticalAlignment = VerticalAlignment.Center;
            t.SetResourceReference(TextBlock.ForegroundProperty, "Cor.Texto");
            return t;
        }

        // Faz um Border reagir ao mouse com o fundo de "hover" do tema.
        public static void Realce(Border b)
        {
            b.Background = Brushes.Transparent;
            b.MouseEnter += delegate { b.SetResourceReference(Border.BackgroundProperty, "Cor.Hover"); };
            b.MouseLeave += delegate { b.Background = Brushes.Transparent; };
        }

        public static Border Botao(UIElement conteudo, string dica, Action clique)
        {
            var b = new Border();
            b.Child = conteudo;
            b.CornerRadius = new CornerRadius(6);
            b.Cursor = Cursors.Hand;
            Realce(b);
            if (!string.IsNullOrEmpty(dica)) b.ToolTip = dica;
            if (clique != null)
            {
                b.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e) { e.Handled = true; clique(); };
            }
            return b;
        }

        public static Border BotaoGlifo(string glifo, double tamanho, string dica, Action clique)
        {
            var b = Botao(Glifo(glifo, tamanho), dica, clique);
            b.Width = tamanho + 22;
            b.Height = tamanho + 22;
            return b;
        }

        public static MenuItem Item(string texto, Action acao)
        {
            var m = new MenuItem();
            m.Header = texto;
            if (acao != null) m.Click += delegate { acao(); };
            else m.IsEnabled = false;
            return m;
        }

        public static MenuItem Marcavel(string texto, bool marcado, Action acao)
        {
            var m = Item(texto, acao);
            m.IsChecked = marcado;
            return m;
        }

        public static ContextMenu UltimoMenu;

        public static void AbrirMenu(ContextMenu menu, UIElement alvo)
        {
            UltimoMenu = menu;
            menu.PlacementTarget = alvo;
            menu.Placement = PlacementMode.MousePoint;
            menu.IsOpen = true;
        }

        // Ícone reserva (inicial do nome num quadrado) para apps sem ícone.
        public static ImageSource IconeLetra(string nome)
        {
            string letra = string.IsNullOrEmpty(nome) ? "?" : nome.Substring(0, 1).ToUpperInvariant();
            var grupo = new DrawingGroup();
            using (var dc = grupo.Open())
            {
                var fundo = new LinearGradientBrush(Color.FromRgb(0x55, 0x5B, 0x6B), Color.FromRgb(0x2A, 0x2E, 0x38), 90);
                dc.DrawRoundedRectangle(fundo, null, new Rect(0, 0, 64, 64), 14, 14);
                var ft = new FormattedText(letra, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
                    new Typeface(FonteTexto, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), 34, Brushes.White, 1.0);
                dc.DrawText(ft, new Point((64 - ft.Width) / 2, (64 - ft.Height) / 2));
            }
            grupo.Freeze();
            var img = new DrawingImage(grupo);
            img.Freeze();
            return img;
        }

        public static Image NovaImagem(double tam)
        {
            var i = new Image();
            i.Width = tam;
            i.Height = tam;
            i.Stretch = Stretch.Uniform;
            RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality);
            return i;
        }

        // Pede o ícone e põe na imagem quando chegar (com reserva se não houver ícone).
        public static void CarregarIcone(Image img, string caminho, double tamDip, string nomeReserva, string caminhoReserva)
        {
            int px = PixelsIcone(tamDip);
            CarregadorIcones.Pedir(caminho, px, delegate (BitmapSource b)
            {
                if (b != null) { img.Source = b; return; }
                if (!string.IsNullOrEmpty(caminhoReserva) && caminhoReserva != caminho)
                {
                    CarregadorIcones.Pedir(caminhoReserva, px, delegate (BitmapSource b2)
                    {
                        img.Source = b2 != null ? (ImageSource)b2 : IconeLetra(nomeReserva);
                    });
                }
                else img.Source = IconeLetra(nomeReserva);
            });
        }

        public static string Capitalizar(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return char.ToUpper(s[0]) + s.Substring(1);
        }
    }
}
