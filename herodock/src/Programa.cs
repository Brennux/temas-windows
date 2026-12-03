// Ponto de entrada do HeroDock.
//
//   HeroDock.exe                         roda a dock e o menu Iniciar
//   HeroDock.exe --sair                  fecha o HeroDock que está rodando (devolve a barra do Windows)
//   HeroDock.exe --restaurar-barra       devolve a barra do Windows (se algo der errado)
//   HeroDock.exe --previa <tema> <png> [busca]   desenha uma prévia da dock + menu numa imagem
//   HeroDock.exe --diagnostico <txt>     lista apps, janelas e como a dock as agrupa (não muda nada)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace HeroDock
{
    internal static class Programa
    {
        [STAThread]
        private static int Main(string[] args)
        {
            string modo = args.Length > 0 ? args[0].ToLowerInvariant() : "";
            try
            {
                switch (modo)
                {
                    case "--restaurar-barra":
                        Config.Carregar();
                        BarraWindows.Mostrar();
                        return 0;
                    case "--sair":
                        return PedirParaSair();
                    case "--previa":
                        if (args.Length < 3) return 1;
                        return ModoPrevia.Executar(args[1], args[2], args.Length > 3 ? args[3] : null);
                    case "--teste":
                        return ModoTeste.Executar(args.Length > 1 ? args[1] : "teste.txt");
                    case "--diagnostico":
                        return Diagnostico.Executar(args.Length > 1 ? args[1] : "diagnostico.txt");
                }
            }
            catch (Exception ex)
            {
                Registro.Erro("Falha no modo " + modo, ex);
                return 3;
            }

            bool primeiro;
            using (var mutex = new Mutex(true, "Local\\HeroDock.UmaInstancia", out primeiro))
            {
                if (!primeiro) return 0;
                Config.Carregar();
                var app = new Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                var ctl = new Controlador(app);
                AppDomain.CurrentDomain.UnhandledException += delegate (object s, UnhandledExceptionEventArgs e)
                {
                    Registro.Erro("Erro fatal", e.ExceptionObject as Exception);
                    Controlador.RestaurarDeEmergencia();
                };
                app.DispatcherUnhandledException += delegate (object s, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
                {
                    Registro.Erro("Erro", e.Exception);
                    e.Handled = true;
                };
                app.SessionEnding += delegate { ctl.Sair(true); };
                app.Startup += delegate { ctl.Iniciar(); };
                app.Run();
                GC.KeepAlive(mutex);
            }
            return 0;
        }

        private static int PedirParaSair()
        {
            IntPtr h = Nativo.FindWindow(null, "HeroDock.Mensagens");
            if (h == IntPtr.Zero) return 0;
            Nativo.PostMessage(h, Nativo.RegisterWindowMessage("HeroDock.Sair"), IntPtr.Zero, IntPtr.Zero);
            return 0;
        }
    }

    // Roda o HeroDock de verdade por alguns segundos, mas sem esconder a barra do Windows,
    // sem capturar a tecla Windows e sem gravar configuração. Anota o que aconteceu e fecha.
    internal static class ModoTeste
    {
        public static int Executar(string arquivo)
        {
            Config.Carregar();
            Config.ModoTeste = true;
            Config.EsconderBarra = false;
            Config.TeclaWindows = false;
            Config.ReservarEspaco = false;
            string log = Path.Combine(Config.Pasta, "erros.log");
            long errosAntes = File.Exists(log) ? new FileInfo(log).Length : 0;

            var sb = new StringBuilder();
            var app = new Application();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var ctl = new Controlador(app);
            int excecoes = 0;
            app.DispatcherUnhandledException += delegate (object s, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
            {
                excecoes++;
                sb.AppendLine("EXCEÇÃO: " + e.Exception);
                e.Handled = true;
            };
            var passo = 0;
            var t = new System.Windows.Threading.DispatcherTimer();
            t.Interval = TimeSpan.FromSeconds(2);
            t.Tick += delegate
            {
                passo++;
                if (passo == 1)
                {
                    sb.AppendLine("Docks: " + ctl.Docks.Count);
                    foreach (var d in ctl.Docks)
                    {
                        long ex = Nativo.EstiloEx(d.Hwnd);
                        sb.AppendLine("  dock " + d.Tela.DeviceName + ": visível=" + d.IsVisible + " pos=" + d.Left + "," + d.Top + " tam=" + d.Width + "x" + d.Height
                            + " noactivate=" + ((ex & Nativo.WS_EX_NOACTIVATE) != 0) + " toolwindow=" + ((ex & Nativo.WS_EX_TOOLWINDOW) != 0)
                            + " fundo=" + d.Painel.FundoNaTela());
                    }
                    sb.AppendLine("Itens: " + ctl.Estado.Itens.Count + " | apps no catálogo: " + ctl.Estado.Apps.Count);
                    var rodando = ctl.Estado.Itens.FirstOrDefault(i => i.Rodando);
                    if (rodando != null && ctl.Docks.Count > 0)
                    {
                        ctl.Previa.Mostrar(ctl.Docks[0].Painel, rodando);
                        sb.AppendLine("Prévia de \"" + rodando.Nome + "\": visível=" + ctl.Previa.IsVisible + " cartões=" + ctl.Previa.Cartoes);
                        // A prévia fecha sozinha se o mouse não estiver nela: confere as miniaturas logo depois de abrir.
                        var confere = new System.Windows.Threading.DispatcherTimer();
                        confere.Interval = TimeSpan.FromMilliseconds(150);
                        confere.Tick += delegate
                        {
                            confere.Stop();
                            sb.AppendLine("Miniaturas DWM registradas: " + ctl.Previa.MiniaturasRegistradas + " de " + ctl.Previa.Cartoes
                                + " | prévia em " + ctl.Previa.Left + "," + ctl.Previa.Top + " " + ctl.Previa.ActualWidth + "x" + ctl.Previa.ActualHeight);
                        };
                        confere.Start();
                    }
                }
                else if (passo == 2)
                {
                    sb.AppendLine("Prévia fechou sozinha com o mouse fora dela: " + !ctl.Previa.IsVisible);
                    ctl.Previa.Esconder();

                    // Menu de contexto da dock (a dock não recebe foco: ele precisa abrir e ficar aberto).
                    if (ctl.Docks.Count > 0)
                    {
                        ctl.MenuDaDock(ctl.Docks[0].Painel);
                        var menuCtx = Ui.UltimoMenu;
                        var confere = new System.Windows.Threading.DispatcherTimer();
                        confere.Interval = TimeSpan.FromMilliseconds(500);
                        confere.Tick += delegate
                        {
                            confere.Stop();
                            sb.AppendLine("Menu de contexto da dock aberto após 0,5 s: " + (menuCtx != null && menuCtx.IsOpen) + " (" + (menuCtx != null ? menuCtx.Items.Count : 0) + " itens)");
                            if (menuCtx != null) menuCtx.IsOpen = false;

                            // Menu Iniciar: abre, confere o foco e devolve o foco à janela de antes.
                            IntPtr antes = Nativo.GetForegroundWindow();
                            ctl.AlternarMenu(ctl.Docks[0]);
                            var confere2 = new System.Windows.Threading.DispatcherTimer();
                            confere2.Interval = TimeSpan.FromMilliseconds(400);
                            confere2.Tick += delegate
                            {
                                confere2.Stop();
                                sb.AppendLine("Menu Iniciar: visível=" + ctl.Menu.IsVisible + " ativo=" + ctl.Menu.IsActive
                                    + " em primeiro plano=" + (Nativo.GetForegroundWindow() == ctl.Menu.Hwnd)
                                    + " pos=" + ctl.Menu.Left + "," + ctl.Menu.Top);
                                ctl.Menu.Esconder();
                                if (antes != IntPtr.Zero) Nativo.TrazerParaFrente(antes);
                            };
                            confere2.Start();
                        };
                        confere.Start();
                    }
                    sb.AppendLine("Temas: " + string.Join(", ", Tema.Disponiveis().Select(x => x.Key)));
                    foreach (var x in Tema.Disponiveis()) sb.AppendLine("  aplicar " + x.Key + ": " + Tema.Aplicar(x.Key));
                    Tema.Aplicar(Config.Tema);
                }
                else
                {
                    t.Stop();
                    long errosDepois = File.Exists(log) ? new FileInfo(log).Length : 0;
                    sb.AppendLine("Exceções na interface: " + excecoes);
                    sb.AppendLine("erros.log cresceu: " + (errosDepois - errosAntes) + " bytes");
                    if (errosDepois > errosAntes)
                    {
                        using (var fs = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        {
                            fs.Seek(errosAntes, SeekOrigin.Begin);
                            sb.AppendLine(new StreamReader(fs, Encoding.UTF8).ReadToEnd());
                        }
                    }
                    File.WriteAllText(arquivo, sb.ToString(), Encoding.UTF8);
                    ctl.Sair(true);
                }
            };
            app.Startup += delegate { ctl.Iniciar(); t.Start(); };
            app.Run();
            return excecoes == 0 ? 0 : 4;
        }
    }

    // Desenha dock + menu numa imagem, sem abrir janelas nem mexer na barra do Windows.
    internal static class ModoPrevia
    {
        public static int Executar(string temaId, string saida, string busca)
        {
            var app = new Application();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            Tema.InstalarEstilos();
            if (!Tema.Aplicar(temaId)) return 2;
            CarregadorIcones.Sincrono = true;

            var apps = Catalogo.CarregarApps();
            var estado = new Estado();
            estado.DefinirApps(apps);
            Config.Dock = Catalogo.Padroes(apps, Controlador.PADROES_DOCK, 8);
            Config.Menu = Catalogo.Padroes(apps, Controlador.PADROES_MENU, 18);
            estado.Atualizar(true);

            const double W = 1500, H = 1000;
            var cena = new System.Windows.Controls.Grid();
            cena.Width = W;
            cena.Height = H;
            cena.Background = new LinearGradientBrush(Color.FromRgb(0x3A, 0x44, 0x52), Color.FromRgb(0x10, 0x13, 0x19), 90);

            var menu = new MenuIniciar(null, estado);
            menu.DefinirUsuario("Herói");
            string raiz = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".."));
            menu.RecentesFixos = new[]
            {
                Path.Combine(raiz, "README.md"),
                Path.Combine(raiz, "temas", temaId, "previa.png"),
                Path.Combine(raiz, "gerar.js"),
                Path.Combine(raiz, "instalar.bat"),
                Path.Combine(raiz, "herodock", "temas", temaId, "tema.xaml"),
                Path.Combine(raiz, "gerador", "temas.js"),
            }.Where(File.Exists).ToList();
            var conteudoMenu = menu.DesanexarConteudo();
            if (!string.IsNullOrEmpty(busca)) menu.Pesquisar(busca);
            conteudoMenu.HorizontalAlignment = HorizontalAlignment.Center;
            conteudoMenu.VerticalAlignment = VerticalAlignment.Top;
            conteudoMenu.Margin = new Thickness(0, H - PainelDock.ALTURA_FUNDO - PainelDock.MARGEM_BAIXO - 10 - MenuIniciar.ALTURA, 0, 0);
            cena.Children.Add(conteudoMenu);

            var painel = new PainelDock(null, null);
            painel.LarguraJanela = W;
            painel.Width = W;
            painel.HorizontalAlignment = HorizontalAlignment.Left;
            painel.VerticalAlignment = VerticalAlignment.Bottom;
            painel.SemRotulo = true; // com o menu aberto, o nome do ícone não aparece (cobriria o menu)
            painel.Reconstruir(estado.Itens);
            cena.Children.Add(painel);

            Desenhar(cena, W, H);
            painel.SimularMouse(2);
            var img = Desenhar(cena, W, H);

            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(img));
            using (var fs = File.Create(saida)) enc.Save(fs);
            return 0;
        }

        private static RenderTargetBitmap Desenhar(FrameworkElement e, double w, double h)
        {
            e.Measure(new Size(w, h));
            e.Arrange(new Rect(0, 0, w, h));
            e.UpdateLayout();
            var rtb = new RenderTargetBitmap((int)w, (int)h, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(e);
            return rtb;
        }
    }

    // Relatório só de leitura para conferir se a dock reconhece os apps e janelas deste PC.
    internal static class Diagnostico
    {
        public static int Executar(string arquivo)
        {
            var sb = new StringBuilder();
            sb.AppendLine("HeroDock - diagnóstico " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("Windows " + Environment.OSVersion.Version + " | escala " + Ui.Escala + " | .NET " + Environment.Version);
            sb.AppendLine("Temas: " + string.Join(", ", Tema.Disponiveis().Select(t => t.Key + " (" + t.Value + ")")));
            foreach (var s in System.Windows.Forms.Screen.AllScreens)
                sb.AppendLine("Monitor " + s.DeviceName + (s.Primary ? " (principal)" : "") + ": tela " + s.Bounds + " área útil " + s.WorkingArea);

            IntPtr barra = Nativo.FindWindow("Shell_TrayWnd", null);
            sb.AppendLine("Barra do Windows: " + (barra == IntPtr.Zero ? "não encontrada" : (Nativo.IsWindowVisible(barra) ? "visível" : "escondida"))
                + ", ocultar automaticamente = " + ((BarraWindows.LerEstado() & Nativo.ABS_AUTOHIDE) != 0 ? "sim" : "não"));

            var relogio = Stopwatch.StartNew();
            var apps = Catalogo.CarregarApps();
            sb.AppendLine();
            sb.AppendLine("Apps no catálogo: " + apps.Count + " (" + relogio.ElapsedMilliseconds + " ms)");
            foreach (var a in apps) sb.AppendLine("  " + a.Nome + "  |  " + a.Id + "  |  " + (a.Alvo ?? "-"));

            var estado = new Estado();
            estado.DefinirApps(apps);
            Config.Carregar(); // só leitura: nada é salvo neste modo
            if (Config.Dock.Count == 0) Config.Dock = Catalogo.Padroes(apps, Controlador.PADROES_DOCK, 8);
            if (Config.Menu.Count == 0) Config.Menu = Catalogo.Padroes(apps, Controlador.PADROES_MENU, 18);
            sb.AppendLine();
            sb.AppendLine("Fixados na dock: " + string.Join(", ", Config.Dock));
            sb.AppendLine("Fixados no Iniciar: " + string.Join(", ", Config.Menu));

            sb.AppendLine();
            sb.AppendLine("Janelas que iriam para a dock:");
            foreach (var j in Janelas.Listar(new HashSet<IntPtr>()))
                sb.AppendLine("  " + j.Titulo + "  |  " + j.Exe + "  |  " + (j.Aumid ?? "-"));

            estado.Atualizar(true);
            sb.AppendLine();
            sb.AppendLine("Itens da dock:");
            foreach (var it in estado.Itens)
                sb.AppendLine("  " + (it.Fixado ? "[fixo] " : "       ") + it.Nome + "  |  " + it.Chave + "  |  janelas: " + it.Janelas.Count
                    + (it.Ativo ? "  (em foco)" : "") + "  |  ícone: " + it.CaminhoIcone);

            relogio.Restart();
            int achados = Catalogo.BuscarArquivos("readme", 5).Count;
            sb.AppendLine();
            sb.AppendLine("Busca de arquivos (\"readme\"): " + achados + " resultado(s) em " + relogio.ElapsedMilliseconds + " ms");
            sb.AppendLine("Arquivos recentes: " + Catalogo.Recentes(6).Count);

            File.WriteAllText(arquivo, sb.ToString(), Encoding.UTF8);
            return 0;
        }
    }
}
