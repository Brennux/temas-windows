// Esconde a barra de tarefas do Windows enquanto o HeroDock roda e a devolve ao sair.
// A barra é colocada em "ocultar automaticamente" para liberar o espaço dela na tela;
// o estado original fica salvo na configuração para poder ser restaurado mesmo
// depois de um travamento (HeroDock.exe --restaurar-barra).
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace HeroDock
{
    internal static class BarraWindows
    {
        private static bool escondida;
        private static DateTime pausaAte = DateTime.MinValue;

        public static bool Escondida { get { return escondida; } }

        private static List<IntPtr> Barras()
        {
            var l = new List<IntPtr>();
            IntPtr p = Nativo.FindWindow("Shell_TrayWnd", null);
            if (p != IntPtr.Zero) l.Add(p);
            IntPtr s = IntPtr.Zero;
            while ((s = Nativo.FindWindowEx(IntPtr.Zero, s, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero) l.Add(s);
            return l;
        }

        private static Nativo.APPBARDATA Dados()
        {
            var d = new Nativo.APPBARDATA();
            d.cbSize = Marshal.SizeOf(typeof(Nativo.APPBARDATA));
            d.hWnd = Nativo.FindWindow("Shell_TrayWnd", null);
            return d;
        }

        public static int LerEstado()
        {
            var d = Dados();
            return (int)Nativo.SHAppBarMessage(Nativo.ABM_GETSTATE, ref d).ToUInt32();
        }

        private static void DefinirEstado(int estado)
        {
            var d = Dados();
            d.lParam = new IntPtr(estado);
            Nativo.SHAppBarMessage(Nativo.ABM_SETSTATE, ref d);
        }

        public static void Esconder()
        {
            if (Config.ModoTeste) return;
            if (Config.AutoOcultarOriginal < 0)
            {
                Config.AutoOcultarOriginal = (LerEstado() & Nativo.ABS_AUTOHIDE) != 0 ? 1 : 0;
                Config.Salvar();
            }
            DefinirEstado(Nativo.ABS_AUTOHIDE);
            foreach (var b in Barras()) Nativo.ShowWindow(b, Nativo.SW_HIDE);
            escondida = true;
        }

        public static void Mostrar()
        {
            if (Config.AutoOcultarOriginal >= 0)
            {
                DefinirEstado(Config.AutoOcultarOriginal == 1 ? Nativo.ABS_AUTOHIDE : Nativo.ABS_ALWAYSONTOP);
                Config.AutoOcultarOriginal = -1;
                Config.Salvar();
            }
            foreach (var b in Barras()) Nativo.ShowWindow(b, Nativo.SW_SHOW);
            escondida = false;
        }

        // O Explorer às vezes mostra a barra de novo (ex.: ao mudar de monitor); escondemos outra vez.
        public static void Vigiar()
        {
            if (!escondida || DateTime.Now < pausaAte) return;
            foreach (var b in Barras())
            {
                if (Nativo.IsWindowVisible(b)) Nativo.ShowWindow(b, Nativo.SW_HIDE);
            }
        }

        // O Explorer foi reiniciado e recriou a barra.
        public static void Reaplicar()
        {
            if (escondida) Esconder();
        }
    }

    // Reserva uma faixa no pé do monitor para a dock (janelas maximizadas param acima dela).
    internal class ReservaEspaco
    {
        private readonly IntPtr hwnd;
        private readonly uint mensagem;
        private bool registrada;

        public ReservaEspaco(IntPtr hwnd, uint mensagemDeAviso)
        {
            this.hwnd = hwnd;
            mensagem = mensagemDeAviso;
        }

        public void Aplicar(Nativo.RECT monitor, int alturaPx)
        {
            var d = new Nativo.APPBARDATA();
            d.cbSize = Marshal.SizeOf(typeof(Nativo.APPBARDATA));
            d.hWnd = hwnd;
            if (!registrada)
            {
                d.uCallbackMessage = mensagem;
                Nativo.SHAppBarMessage(Nativo.ABM_NEW, ref d);
                registrada = true;
            }
            d.uEdge = Nativo.ABE_BOTTOM;
            d.rc.Left = monitor.Left;
            d.rc.Right = monitor.Right;
            d.rc.Bottom = monitor.Bottom;
            d.rc.Top = monitor.Bottom - alturaPx;
            Nativo.SHAppBarMessage(Nativo.ABM_QUERYPOS, ref d);
            d.rc.Top = d.rc.Bottom - alturaPx;
            Nativo.SHAppBarMessage(Nativo.ABM_SETPOS, ref d);
        }

        public void Remover()
        {
            if (!registrada) return;
            var d = new Nativo.APPBARDATA();
            d.cbSize = Marshal.SizeOf(typeof(Nativo.APPBARDATA));
            d.hWnd = hwnd;
            Nativo.SHAppBarMessage(Nativo.ABM_REMOVE, ref d);
            registrada = false;
        }
    }
}
