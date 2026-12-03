// Tecla Windows sozinha abre o menu do HeroDock. Combinações (Win+E, Win+D,
// Win+Shift+S...) continuam funcionando normalmente.
//
// Como funciona: quando a tecla Windows é solta sem outra tecla no meio, a gente
// segura essa soltura, envia uma tecla "sem uso" (0xE8) e só então solta o Windows.
// Para o sistema virou uma combinação, então o Iniciar dele não abre.
using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;

namespace HeroDock
{
    internal static class Teclado
    {
        private static IntPtr gancho = IntPtr.Zero;
        private static Nativo.HookProc procedimento; // referência mantida para o GC não coletar
        private static bool winPressionada;
        private static bool outraTecla;
        private static Dispatcher ui;
        private static Dispatcher threadGancho;

        public static Action AoTocarWindows;

        // O gancho roda numa thread só dele: se a interface estiver ocupada, o teclado
        // do Windows não fica lento (e o Windows não desliga o gancho por demora).
        public static void Instalar(Dispatcher dispatcher)
        {
            if (threadGancho != null) return;
            ui = dispatcher;
            var pronto = new ManualResetEvent(false);
            var t = new Thread(delegate ()
            {
                procedimento = Callback;
                gancho = Nativo.SetWindowsHookEx(Nativo.WH_KEYBOARD_LL, procedimento, Nativo.GetModuleHandle(null), 0);
                if (gancho == IntPtr.Zero) Registro.Erro("Não consegui instalar o atalho da tecla Windows (erro " + Marshal.GetLastWin32Error() + ")", null);
                threadGancho = Dispatcher.CurrentDispatcher;
                pronto.Set();
                Dispatcher.Run();
            });
            t.IsBackground = true;
            t.Name = "HeroDock.Teclado";
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            pronto.WaitOne(2000);
        }

        public static void Remover()
        {
            if (gancho != IntPtr.Zero) Nativo.UnhookWindowsHookEx(gancho);
            gancho = IntPtr.Zero;
            if (threadGancho != null) threadGancho.BeginInvokeShutdown(DispatcherPriority.Normal);
            threadGancho = null;
        }

        private static IntPtr Callback(int code, IntPtr wParam, IntPtr lParam)
        {
            if (code >= 0)
            {
                var k = (Nativo.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Nativo.KBDLLHOOKSTRUCT));
                bool injetada = (k.flags & Nativo.LLKHF_INJECTED) != 0;
                int msg = wParam.ToInt32();
                bool desce = msg == Nativo.WM_KEYDOWN || msg == Nativo.WM_SYSKEYDOWN;
                bool sobe = msg == Nativo.WM_KEYUP || msg == Nativo.WM_SYSKEYUP;
                bool ehWin = k.vkCode == Nativo.VK_LWIN || k.vkCode == Nativo.VK_RWIN;

                if (!injetada)
                {
                    if (ehWin && desce)
                    {
                        if (!winPressionada) { winPressionada = true; outraTecla = false; }
                    }
                    else if (!ehWin && desce && winPressionada)
                    {
                        outraTecla = true;
                    }
                    else if (ehWin && sobe && winPressionada)
                    {
                        winPressionada = false;
                        if (!outraTecla && Config.TeclaWindows && AoTocarWindows != null)
                        {
                            Nativo.keybd_event(Nativo.VK_MASCARA, 0, 0, UIntPtr.Zero);
                            Nativo.keybd_event(Nativo.VK_MASCARA, 0, Nativo.KEYEVENTF_KEYUP, UIntPtr.Zero);
                            Nativo.keybd_event((byte)k.vkCode, 0, Nativo.KEYEVENTF_KEYUP, UIntPtr.Zero);
                            ui.BeginInvoke(AoTocarWindows);
                            return new IntPtr(1); // engole a soltura original
                        }
                    }
                }
            }
            return Nativo.CallNextHookEx(gancho, code, wParam, lParam);
        }
    }
}
