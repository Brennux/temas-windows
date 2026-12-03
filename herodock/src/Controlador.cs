// Liga as peças: estado das janelas, uma dock por monitor, prévia, menu Iniciar,
// tecla Windows, barra do Windows escondida, tela cheia e menus de contexto.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;

namespace HeroDock
{
    internal class Controlador
    {
        // Apps fixados automaticamente na primeira vez (os que existirem no PC).
        public static readonly string[] PADROES_DOCK =
        {
            "Microsoft.Windows.Explorer", "MSEdge", "Chrome", "VisualStudioCode", "WindowsTerminal",
            "Spotify", "WhatsApp", "immersivecontrolpanel"
        };
        public static readonly string[] PADROES_MENU =
        {
            "MSEdge", "Chrome", "Microsoft.Windows.Explorer", "immersivecontrolpanel", "WindowsStore",
            "WindowsCalculator", "WindowsNotepad", "notepad.exe", "Microsoft.Paint", "mspaint.exe",
            "Windows.Photos", "ScreenSketch", "WindowsCamera", "WindowsAlarms", "WindowsTerminal",
            "VisualStudioCode", "WINWORD.EXE", "EXCEL.EXE", "POWERPNT.EXE", "Spotify", "WhatsApp"
        };

        public readonly Estado Estado = new Estado();
        public readonly List<JanelaDock> Docks = new List<JanelaDock>();
        public MenuIniciar Menu;
        public JanelaPrevia Previa;
        public uint MensagemAppBar;
        public readonly Dispatcher Dispatcher;

        private readonly Application app;
        private HwndSource mensagens;
        private int msgShell, msgTaskbar, msgSair;
        private DispatcherTimer tique, atrasoPrevia, atrasoAtualizar, atrasoTelas;
        private ItemDock itemHover;
        private PainelDock painelHover;
        private bool primeiraVez, saindo, carregandoCatalogo;
        private DateTime catalogoEm = DateTime.MinValue;

        public Controlador(Application app)
        {
            this.app = app;
            Dispatcher = app.Dispatcher;
        }

        public void Iniciar()
        {
            primeiraVez = Config.PrimeiraVez;
            Tema.InstalarEstilos();
            if (!Tema.Aplicar(Config.Tema))
            {
                var temas = Tema.Disponiveis();
                if (temas.Count == 0 || !Tema.Aplicar(temas[0].Key))
                {
                    MessageBox.Show("Não encontrei a pasta \"temas\" ao lado do HeroDock.exe.", "HeroDock", MessageBoxButton.OK, MessageBoxImage.Error);
                    app.Shutdown();
                    return;
                }
                Config.Tema = temas[0].Key;
            }

            MensagemAppBar = (uint)Nativo.RegisterWindowMessage("HeroDock.AppBar");
            CriarJanelaDeMensagens();
            if (Config.EsconderBarra) BarraWindows.Esconder();

            Menu = new MenuIniciar(this, Estado);
            Previa = new JanelaPrevia(this);
            Estado.Mudou += AoMudarEstado;
            CriarDocks();
            Estado.Atualizar(true);
            Menu.AtualizarFixados();

            Teclado.AoTocarWindows = delegate { AlternarMenu(null); };
            if (!Config.ModoTeste) Teclado.Instalar(Dispatcher);

            tique = NovoTimer(500, Tique);
            tique.Start();
            atrasoPrevia = NovoTimer(450, delegate
            {
                atrasoPrevia.Stop();
                if (itemHover == null || painelHover == null || Menu.IsVisible) return;
                var it = ItemAtual(itemHover.Chave);
                if (it != null && it.Rodando) Previa.Mostrar(painelHover, it);
            });
            atrasoAtualizar = NovoTimer(120, delegate { atrasoAtualizar.Stop(); Estado.Atualizar(false); });
            atrasoTelas = NovoTimer(1000, delegate { atrasoTelas.Stop(); CriarDocks(); });
            SystemEvents.DisplaySettingsChanged += AoMudarTelas;

            CarregarCatalogo();
        }

        private DispatcherTimer NovoTimer(int ms, Action acao)
        {
            var t = new DispatcherTimer();
            t.Interval = TimeSpan.FromMilliseconds(ms);
            if (acao != null) t.Tick += delegate { acao(); };
            return t;
        }

        // ------------------------------------------------------------ janelas do HeroDock

        private void CriarDocks()
        {
            foreach (var d in Docks) d.Close();
            Docks.Clear();
            foreach (var tela in System.Windows.Forms.Screen.AllScreens)
            {
                var d = new JanelaDock(this, tela);
                Docks.Add(d);
                d.Show();
                d.Painel.Reconstruir(Estado.Itens);
            }
            Estado.MinhasJanelas.Clear();
            foreach (var d in Docks) Estado.MinhasJanelas.Add(d.Hwnd);
        }

        private void AoMudarTelas(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(delegate { atrasoTelas.Stop(); atrasoTelas.Start(); }));
        }

        private void CriarJanelaDeMensagens()
        {
            var p = new HwndSourceParameters("HeroDock.Mensagens");
            p.WindowStyle = 0;                 // janela comum, nunca mostrada (recebe avisos do Explorer)
            p.ExtendedWindowStyle = 0x80;      // WS_EX_TOOLWINDOW
            p.Width = 0;
            p.Height = 0;
            mensagens = new HwndSource(p);
            mensagens.AddHook(Mensagem);
            msgShell = Nativo.RegisterWindowMessage("SHELLHOOK");
            msgTaskbar = Nativo.RegisterWindowMessage("TaskbarCreated");
            msgSair = Nativo.RegisterWindowMessage("HeroDock.Sair");
            Nativo.RegisterShellHookWindow(mensagens.Handle);
        }

        private IntPtr Mensagem(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == msgShell && msgShell != 0)
            {
                int codigo = wParam.ToInt32();
                if (codigo == 0x8006) Estado.MarcarAtencao(lParam);   // HSHELL_FLASH: app pedindo atenção
                AtualizarEmBreve();
            }
            else if (msg == msgTaskbar && msgTaskbar != 0)
            {
                // O Explorer reiniciou: esconde a barra nova e registra a reserva de espaço de novo.
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    BarraWindows.Reaplicar();
                    CriarDocks();
                }), DispatcherPriority.Background);
            }
            else if (msg == msgSair && msgSair != 0)
            {
                handled = true;
                Dispatcher.BeginInvoke(new Action(delegate { Sair(true); }));
            }
            return IntPtr.Zero;
        }

        // ------------------------------------------------------------ estado

        private void Tique()
        {
            Estado.Atualizar(false);
            BarraWindows.Vigiar();
            VerificarTelaCheia();
        }

        public void AtualizarEmBreve()
        {
            if (atrasoAtualizar == null) return;
            atrasoAtualizar.Stop();
            atrasoAtualizar.Start();
        }

        private void AoMudarEstado()
        {
            foreach (var d in Docks) d.Painel.Reconstruir(Estado.Itens);
            if (Previa != null && Previa.IsVisible) Previa.Sincronizar(ItemAtual(Previa.ChaveAtual));
        }

        private ItemDock ItemAtual(string chave)
        {
            if (chave == null) return null;
            return Estado.Itens.FirstOrDefault(i => string.Equals(i.Chave, chave, StringComparison.OrdinalIgnoreCase));
        }

        private bool MinhaJanela(IntPtr h)
        {
            if (Estado.MinhasJanelas.Contains(h)) return true;
            return (Menu != null && h == Menu.Hwnd) || (Previa != null && h == Previa.Hwnd);
        }

        // Esconde a dock do monitor onde há um app em tela cheia (vídeo, jogo, apresentação).
        private void VerificarTelaCheia()
        {
            IntPtr fg = Nativo.GetForegroundWindow();
            Nativo.RECT r = new Nativo.RECT();
            bool candidata = false;
            if (fg != IntPtr.Zero && !MinhaJanela(fg))
            {
                string cls = Nativo.Classe(fg);
                long estilo = Nativo.Estilo(fg);
                bool comBorda = (estilo & 0x00C00000L) == 0x00C00000L;  // WS_CAPTION
                bool maximizada = (estilo & 0x01000000L) != 0;          // WS_MAXIMIZE (não é tela cheia)
                candidata = cls != "Progman" && cls != "WorkerW" && cls != "Shell_TrayWnd" && !comBorda && !maximizada
                            && Nativo.GetWindowRect(fg, out r);
            }
            foreach (var d in Docks)
            {
                var b = d.Tela.Bounds;
                bool cheia = candidata && r.Left <= b.Left && r.Top <= b.Top && r.Right >= b.Right && r.Bottom >= b.Bottom;
                if (cheia && d.IsVisible)
                {
                    d.OcultaPorTelaCheia = true;
                    d.Hide();
                }
                else if (!cheia && d.OcultaPorTelaCheia)
                {
                    d.OcultaPorTelaCheia = false;
                    d.Show();
                    d.ReafirmarTopo();
                }
            }
        }

        public void AvisoTelaCheia(JanelaDock d, bool cheia)
        {
            VerificarTelaCheia();
        }

        // ------------------------------------------------------------ catálogo de apps

        private void CarregarCatalogo()
        {
            if (carregandoCatalogo) return;
            carregandoCatalogo = true;
            var t = new Thread(delegate ()
            {
                List<AppInfo> apps = null;
                try { apps = Catalogo.CarregarApps(); }
                catch (Exception ex) { Registro.Erro("Não consegui listar os apps instalados", ex); }
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    carregandoCatalogo = false;
                    if (apps != null) AoCarregarCatalogo(apps);
                }));
            });
            t.SetApartmentState(ApartmentState.STA);
            t.IsBackground = true;
            t.Name = "HeroDock.Catalogo";
            t.Start();
        }

        private void AoCarregarCatalogo(List<AppInfo> apps)
        {
            catalogoEm = DateTime.Now;
            Estado.DefinirApps(apps);
            if (primeiraVez)
            {
                primeiraVez = false;
                if (Config.Dock.Count == 0) Config.Dock = Catalogo.Padroes(apps, PADROES_DOCK, 8);
                if (Config.Menu.Count == 0) Config.Menu = Catalogo.Padroes(apps, PADROES_MENU, 18);
                Config.Salvar();
            }
            Estado.Atualizar(true);
            Menu.AoCarregarApps();
        }

        // ------------------------------------------------------------ ações da dock

        public void AlternarMenu(JanelaDock d)
        {
            if (Menu.IsVisible)
            {
                Menu.Esconder();
                return;
            }
            Previa.Esconder();
            atrasoPrevia.Stop();
            var tela = d != null ? d.Tela : System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position);
            if ((DateTime.Now - catalogoEm).TotalMinutes > 3) CarregarCatalogo(); // apps instalados há pouco
            Menu.Abrir(tela);
        }

        public void AoEntrarItem(PainelDock p, ItemDock it)
        {
            itemHover = it;
            painelHover = p;
            atrasoPrevia.Stop();
            if (!it.Rodando || Menu.IsVisible) return;
            if (Previa.IsVisible)
            {
                if (Previa.ChaveAtual != it.Chave) Previa.Mostrar(p, ItemAtual(it.Chave) ?? it);
                return;
            }
            atrasoPrevia.Start();
        }

        public void AoSairItem(PainelDock p, ItemDock it)
        {
            if (itemHover != null && itemHover.Chave == it.Chave) itemHover = null;
            atrasoPrevia.Stop();
        }

        public void ClicarItem(PainelDock p, ItemDock item)
        {
            Menu.Esconder();
            atrasoPrevia.Stop();
            var it = ItemAtual(item.Chave) ?? item;
            if (!it.Rodando)
            {
                Previa.Esconder();
                it.Abrir();
                p.Saltar(it);
                return;
            }
            Previa.Esconder();
            IntPtr fg = Nativo.GetForegroundWindow();
            if (it.Janelas.Count == 1)
            {
                IntPtr h = it.Janelas[0].Hwnd;
                if (fg == h && !Nativo.IsIconic(h)) Nativo.ShowWindow(h, Nativo.SW_MINIMIZE);
                else Nativo.TrazerParaFrente(h);
            }
            else
            {
                // Várias janelas: traz a mais recente; se uma delas já está na frente, passa para a próxima.
                bool algumaNaFrente = it.Janelas.Any(j => j.Hwnd == fg);
                IntPtr alvo = algumaNaFrente ? it.Janelas[it.Janelas.Count - 1].Hwnd : it.Janelas[0].Hwnd;
                Nativo.TrazerParaFrente(alvo);
            }
            AtualizarEmBreve();
        }

        public void NovaJanela(PainelDock p, ItemDock it)
        {
            Menu.Esconder();
            it.Abrir();
            if (p != null) p.Saltar(it);
        }

        public void Focar(IntPtr h)
        {
            Nativo.TrazerParaFrente(h);
            AtualizarEmBreve();
        }

        public void AbrirApp(AppInfo a)
        {
            a.Abrir();
            var it = Estado.Itens.FirstOrDefault(i => i.App != null && string.Equals(i.App.Id, a.Id, StringComparison.OrdinalIgnoreCase));
            if (it != null && !it.Rodando)
            {
                foreach (var d in Docks) d.Painel.Saltar(it);
            }
        }

        public void ConfiguracoesRapidas()
        {
            Menu.Esconder();
            Nativo.AtalhoWindows((byte)'A');
        }

        public void Notificacoes()
        {
            Menu.Esconder();
            Nativo.AtalhoWindows((byte)'N');
        }

        // ------------------------------------------------------------ fixar / mover

        public void AlternarFixoDock(string chave)
        {
            if (Config.Dock.Contains(chave)) Config.Dock.Remove(chave);
            else Config.Dock.Add(chave);
            Config.Salvar();
            Estado.Atualizar(true);
        }

        private void MoverNaDock(string chave, int delta)
        {
            int i = Config.Dock.IndexOf(chave);
            int j = i + delta;
            if (i < 0 || j < 0 || j >= Config.Dock.Count) return;
            Config.Dock.RemoveAt(i);
            Config.Dock.Insert(j, chave);
            Config.Salvar();
            Estado.Atualizar(true);
        }

        public void AlternarFixoMenu(AppInfo a)
        {
            string chave = "app:" + a.Id;
            if (Config.Menu.Contains(chave)) Config.Menu.Remove(chave);
            else Config.Menu.Add(chave);
            Config.Salvar();
            Menu.AtualizarFixados();
        }

        public void MoverNoMenuParaInicio(AppInfo a)
        {
            string chave = "app:" + a.Id;
            Config.Menu.Remove(chave);
            Config.Menu.Insert(0, chave);
            Config.Salvar();
            Menu.AtualizarFixados();
        }

        // ------------------------------------------------------------ menus de contexto

        public void MenuDoItem(PainelDock p, ItemDock item, FrameworkElement alvo)
        {
            Previa.Esconder();
            atrasoPrevia.Stop();
            var it = ItemAtual(item.Chave) ?? item;
            var cm = new ContextMenu();
            cm.Items.Add(Ui.Item(it.Rodando ? "Abrir nova janela" : "Abrir", delegate { NovaJanela(p, it); }));
            cm.Items.Add(new Separator());

            string chave = Estado.ChaveParaFixar(it);
            bool fixo = Config.Dock.Contains(chave);
            cm.Items.Add(Ui.Item(fixo ? "Desafixar da dock" : "Fixar na dock", delegate { AlternarFixoDock(chave); }));
            if (fixo)
            {
                int i = Config.Dock.IndexOf(chave);
                if (i > 0) cm.Items.Add(Ui.Item("Mover para a esquerda", delegate { MoverNaDock(chave, -1); }));
                if (i < Config.Dock.Count - 1) cm.Items.Add(Ui.Item("Mover para a direita", delegate { MoverNaDock(chave, 1); }));
            }
            if (it.App != null && Estado.AppPorId(it.App.Id) != null)
            {
                var a = Estado.AppPorId(it.App.Id);
                bool noMenu = Config.Menu.Contains("app:" + a.Id);
                cm.Items.Add(Ui.Item(noMenu ? "Desafixar do Iniciar" : "Fixar no Iniciar", delegate { AlternarFixoMenu(a); }));
            }
            if (it.Rodando)
            {
                cm.Items.Add(new Separator());
                var janelas = it.Janelas.Select(j => j.Hwnd).ToList();
                string texto = janelas.Count == 1 ? "Fechar janela" : "Fechar todas as " + janelas.Count + " janelas";
                cm.Items.Add(Ui.Item(texto, delegate
                {
                    foreach (var h in janelas) Nativo.PostMessage(h, Nativo.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                    AtualizarEmBreve();
                }));
            }
            Ui.AbrirMenu(cm, alvo);
        }

        public void MenuDaDock(FrameworkElement alvo)
        {
            Previa.Esconder();
            var cm = new ContextMenu();

            var temas = new MenuItem();
            temas.Header = "Tema";
            foreach (var t in Tema.Disponiveis())
            {
                string id = t.Key;
                temas.Items.Add(Ui.Marcavel(t.Value, id == Tema.Atual, delegate { TrocarTema(id); }));
            }
            cm.Items.Add(temas);
            cm.Items.Add(new Separator());

            cm.Items.Add(Ui.Marcavel("Esconder a barra de tarefas do Windows", Config.EsconderBarra, AlternarBarra));
            var reserva = Ui.Marcavel("Reservar espaço para a dock", Config.ReservarEspaco, AlternarReserva);
            reserva.IsEnabled = Config.EsconderBarra;
            reserva.ToolTip = "Janelas maximizadas param acima da dock em vez de ficar por baixo dela";
            cm.Items.Add(reserva);
            cm.Items.Add(Ui.Marcavel("Tecla Windows abre o menu do HeroDock", Config.TeclaWindows, delegate
            {
                Config.TeclaWindows = !Config.TeclaWindows;
                Config.Salvar();
            }));
            bool comWindows = false;
            try { comWindows = Config.IniciarComWindows; } catch { }
            cm.Items.Add(Ui.Marcavel("Iniciar com o Windows", comWindows, delegate
            {
                try { Config.IniciarComWindows = !comWindows; }
                catch (Exception ex) { Registro.Erro("Não consegui mudar o início automático", ex); }
            }));
            cm.Items.Add(new Separator());
            cm.Items.Add(Ui.Item("Gerenciador de Tarefas", delegate { Catalogo.Executar("taskmgr.exe", null); }));
            cm.Items.Add(Ui.Item("Mostrar a área de trabalho", delegate { Nativo.AtalhoWindows((byte)'D'); }));
            cm.Items.Add(new Separator());
            cm.Items.Add(Ui.Item("Sair do HeroDock", delegate { Sair(true); }));
            Ui.AbrirMenu(cm, alvo);
        }

        private void TrocarTema(string id)
        {
            if (!Tema.Aplicar(id)) return;
            Config.Tema = id;
            Config.Salvar();
        }

        private void AlternarBarra()
        {
            Config.EsconderBarra = !Config.EsconderBarra;
            if (Config.EsconderBarra) BarraWindows.Esconder();
            else BarraWindows.Mostrar();
            Config.Salvar();
            Reposicionar();
        }

        private void AlternarReserva()
        {
            Config.ReservarEspaco = !Config.ReservarEspaco;
            Config.Salvar();
            Reposicionar();
        }

        // A área de trabalho do Windows demora um pouco para mudar depois de mexer na barra.
        private void Reposicionar()
        {
            foreach (var d in Docks)
            {
                d.AplicarReserva();
                d.Posicionar();
            }
            var t = NovoTimer(900, null);
            t.Tick += delegate
            {
                t.Stop();
                foreach (var d in Docks) d.Posicionar();
            };
            t.Start();
        }

        // ------------------------------------------------------------ saída

        public void Sair(bool encerrar)
        {
            if (saindo) return;
            saindo = true;
            try { Teclado.Remover(); } catch { }
            try { if (tique != null) tique.Stop(); } catch { }
            try
            {
                foreach (var d in Docks) d.Close();
                Docks.Clear();
            }
            catch { }
            try { if (BarraWindows.Escondida) BarraWindows.Mostrar(); } catch { }
            try { if (mensagens != null) Nativo.DeregisterShellHookWindow(mensagens.Handle); } catch { }
            try { SystemEvents.DisplaySettingsChanged -= AoMudarTelas; } catch { }
            Config.Salvar();
            if (encerrar) app.Shutdown();
        }

        // Último recurso (erro fatal): devolve a barra do Windows.
        public static void RestaurarDeEmergencia()
        {
            try { Teclado.Remover(); } catch { }
            try { if (BarraWindows.Escondida) BarraWindows.Mostrar(); } catch { }
        }
    }
}
