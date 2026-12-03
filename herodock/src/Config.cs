// Configurações salvas em %APPDATA%\HeroDock\config.txt (texto simples, chave=valor)
// e registro de erros em %APPDATA%\HeroDock\erros.log.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace HeroDock
{
    internal static class Config
    {
        public static string Tema = "batman";
        public static bool EsconderBarra = true;
        public static bool ReservarEspaco = true;
        public static bool TeclaWindows = true;
        public static int AutoOcultarOriginal = -1; // estado da barra do Windows antes do HeroDock
        public static List<string> Dock = new List<string>();
        public static List<string> Menu = new List<string>();
        public static bool PrimeiraVez = true;
        public static bool ModoTeste; // --teste: não esconde a barra, não usa a tecla Windows, não grava nada

        public static string Pasta
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HeroDock"); }
        }

        private static string Arquivo { get { return Path.Combine(Pasta, "config.txt"); } }

        public static void Carregar()
        {
            if (!File.Exists(Arquivo)) return;
            PrimeiraVez = false;
            Dock.Clear();
            Menu.Clear();
            foreach (string linha in File.ReadAllLines(Arquivo, Encoding.UTF8))
            {
                int eq = linha.IndexOf('=');
                if (eq <= 0 || linha.StartsWith("#")) continue;
                string k = linha.Substring(0, eq).Trim();
                string v = linha.Substring(eq + 1).Trim();
                switch (k)
                {
                    case "tema": Tema = v; break;
                    case "esconderBarra": EsconderBarra = v == "1"; break;
                    case "reservarEspaco": ReservarEspaco = v == "1"; break;
                    case "teclaWindows": TeclaWindows = v == "1"; break;
                    case "autoOcultarOriginal": int.TryParse(v, out AutoOcultarOriginal); break;
                    case "dock": Dock.Add(v); break;
                    case "menu": Menu.Add(v); break;
                }
            }
        }

        public static void Salvar()
        {
            if (ModoTeste) return;
            try
            {
                Directory.CreateDirectory(Pasta);
                var sb = new StringBuilder();
                sb.AppendLine("# Configurações do HeroDock");
                sb.AppendLine("tema=" + Tema);
                sb.AppendLine("esconderBarra=" + (EsconderBarra ? 1 : 0));
                sb.AppendLine("reservarEspaco=" + (ReservarEspaco ? 1 : 0));
                sb.AppendLine("teclaWindows=" + (TeclaWindows ? 1 : 0));
                sb.AppendLine("autoOcultarOriginal=" + AutoOcultarOriginal);
                foreach (string d in Dock) sb.AppendLine("dock=" + d);
                foreach (string m in Menu) sb.AppendLine("menu=" + m);
                File.WriteAllText(Arquivo, sb.ToString(), Encoding.UTF8);
                PrimeiraVez = false;
            }
            catch (Exception ex) { Registro.Erro("Não consegui salvar a configuração", ex); }
        }

        private const string ChaveRun = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static bool IniciarComWindows
        {
            get
            {
                using (var k = Registry.CurrentUser.OpenSubKey(ChaveRun))
                {
                    return k != null && k.GetValue("HeroDock") != null;
                }
            }
            set
            {
                using (var k = Registry.CurrentUser.CreateSubKey(ChaveRun))
                {
                    if (value) k.SetValue("HeroDock", "\"" + System.Reflection.Assembly.GetExecutingAssembly().Location + "\"");
                    else k.DeleteValue("HeroDock", false);
                }
            }
        }
    }

    internal static class Registro
    {
        public static void Erro(string msg, Exception ex)
        {
            try
            {
                Directory.CreateDirectory(Config.Pasta);
                File.AppendAllText(Path.Combine(Config.Pasta, "erros.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + msg + (ex != null ? "\r\n" + ex : "") + "\r\n\r\n",
                    Encoding.UTF8);
            }
            catch { }
        }
    }
}
