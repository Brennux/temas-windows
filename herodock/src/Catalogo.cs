// Lista de apps instalados (a mesma pasta "shell:AppsFolder" que o Iniciar do
// Windows usa, então inclui apps da Store), arquivos recentes e busca de arquivos
// pelo índice de pesquisa do Windows.
using System;
using System.Collections.Generic;
using System.Data.OleDb;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace HeroDock
{
    internal class AppInfo
    {
        public string Nome;
        public string Id;     // nome de análise em shell:AppsFolder (AUMID ou caminho)
        public string Alvo;   // .exe de destino, quando conhecido
        public string Busca;  // nome normalizado para busca
        public string Pacote; // pasta do pacote (apps da Store), para achar o ícone sem placa

        public string CaminhoIcone
        {
            get
            {
                if (Pacote != null) return "pacote:" + Pacote + "|" + Id;
                return "shell:AppsFolder\\" + Id;
            }
        }

        public void Abrir()
        {
            Catalogo.Executar("explorer.exe", "shell:AppsFolder\\" + Id);
        }
    }

    internal static class Catalogo
    {
        [DllImport("shell32.dll")]
        private static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid rfid, uint flags, IntPtr token, out IntPtr path);

        private static readonly Regex PastaConhecida = new Regex(@"^\{([0-9A-Fa-f-]{36})\}\\(.+)$");
        private static readonly string[] ExtensoesIgnoradas = { ".url", ".chm", ".txt", ".pdf", ".htm", ".html", ".rtf", ".ini", ".log", ".msc" };

        public static void Executar(string arquivo, string argumentos)
        {
            try
            {
                var psi = new ProcessStartInfo(arquivo);
                if (!string.IsNullOrEmpty(argumentos)) psi.Arguments = argumentos;
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                Registro.Erro("Não consegui abrir " + arquivo + " " + argumentos, ex);
            }
        }

        // Precisa rodar numa thread STA (usa COM).
        public static List<AppInfo> CarregarApps()
        {
            var lista = new List<AppInfo>();
            var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Type tipo = Type.GetTypeFromProgID("Shell.Application");
            dynamic shell = Activator.CreateInstance(tipo);
            try
            {
                dynamic pasta = shell.NameSpace("shell:AppsFolder");
                dynamic itens = pasta.Items();
                int total = itens.Count;
                for (int i = 0; i < total; i++)
                {
                    try
                    {
                        dynamic item = itens.Item(i);
                        string nome = item.Name;
                        string id = item.Path;
                        if (string.IsNullOrEmpty(nome) || string.IsNullOrEmpty(id) || !vistos.Add(id)) continue;
                        string alvo = null;
                        try
                        {
                            object v = item.ExtendedProperty("System.Link.TargetParsingPath");
                            if (v != null) alvo = v.ToString();
                        }
                        catch { }
                        if (string.IsNullOrEmpty(alvo)) alvo = ResolverCaminho(id);
                        if (Ignorar(nome, alvo)) continue;
                        string pacote = null;
                        if (id.IndexOf('!') > 0)
                        {
                            try
                            {
                                object v = item.ExtendedProperty("System.AppUserModel.PackageInstallPath");
                                if (v != null && Directory.Exists(v.ToString())) pacote = v.ToString();
                            }
                            catch { }
                        }

                        var app = new AppInfo();
                        app.Nome = nome;
                        app.Id = id;
                        app.Alvo = string.IsNullOrEmpty(alvo) ? null : alvo;
                        app.Pacote = pacote;
                        app.Busca = Normalizar(nome);
                        lista.Add(app);
                    }
                    catch { }
                }
            }
            finally { Marshal.ReleaseComObject(shell); }

            var cultura = new CultureInfo("pt-BR");
            lista.Sort(delegate (AppInfo a, AppInfo b) { return string.Compare(a.Nome, b.Nome, true, cultura); });
            return lista;
        }

        private static bool Ignorar(string nome, string alvo)
        {
            string n = nome.ToLowerInvariant();
            if (n.Contains("uninstall") || n.Contains("desinstalar")) return true;
            if (!string.IsNullOrEmpty(alvo))
            {
                string ext = Path.GetExtension(alvo).ToLowerInvariant();
                if (ExtensoesIgnoradas.Contains(ext)) return true;
                if (alvo.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        // "{GUID-da-pasta}\notepad.exe" -> "C:\Windows\System32\notepad.exe"
        public static string ResolverCaminho(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (id.Length > 3 && id[1] == ':' && id.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return id;
            var m = PastaConhecida.Match(id);
            if (!m.Success) return null;
            IntPtr p;
            if (SHGetKnownFolderPath(new Guid(m.Groups[1].Value), 0, IntPtr.Zero, out p) != 0) return null;
            try { return Path.Combine(Marshal.PtrToStringUni(p), m.Groups[2].Value); }
            finally { Marshal.FreeCoTaskMem(p); }
        }

        // Minúsculas e sem acentos, para "configuracoes" achar "Configurações".
        public static string Normalizar(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            string d = s.ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(d.Length);
            foreach (char c in d)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
            }
            return sb.ToString();
        }

        public static List<AppInfo> BuscarApps(List<AppInfo> apps, string termo, int max)
        {
            string t = Normalizar(termo.Trim());
            if (t.Length == 0) return new List<AppInfo>();
            var pontuados = new List<KeyValuePair<int, AppInfo>>();
            foreach (var a in apps)
            {
                int pos = a.Busca.IndexOf(t, StringComparison.Ordinal);
                if (pos < 0) continue;
                int nota = pos == 0 ? 0 : (a.Busca[pos - 1] == ' ' ? 1 : 2);
                pontuados.Add(new KeyValuePair<int, AppInfo>(nota, a));
            }
            return pontuados.OrderBy(p => p.Key).ThenBy(p => p.Value.Nome.Length).Take(max).Select(p => p.Value).ToList();
        }

        // Atalhos da pasta "Recentes" do Windows (arquivos e pastas abertos por último).
        public static List<string> Recentes(int max)
        {
            try
            {
                string dir = Environment.GetFolderPath(Environment.SpecialFolder.Recent);
                return new DirectoryInfo(dir).GetFiles("*.lnk")
                    .OrderByDescending(f => f.LastWriteTime)
                    .Take(max)
                    .Select(f => f.FullName)
                    .ToList();
            }
            catch { return new List<string>(); }
        }

        // Busca no índice do Windows Search (o mesmo da pesquisa do Iniciar).
        public static List<string> BuscarArquivos(string termo, int max)
        {
            var res = new List<string>();
            string t = (termo ?? "").Trim();
            if (t.Length < 2) return res;
            t = t.Replace("'", "''").Replace("\"", "").Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
            string sql = "SELECT TOP " + max + " System.ItemPathDisplay FROM SystemIndex " +
                         "WHERE SCOPE='file:' AND System.ItemNameDisplay LIKE '%" + t + "%' " +
                         "ORDER BY System.DateModified DESC";
            try
            {
                using (var con = new OleDbConnection("Provider=Search.CollatorDSO;Extended Properties='Application=Windows';"))
                {
                    con.Open();
                    using (var cmd = new OleDbCommand(sql, con))
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            if (!r.IsDBNull(0)) res.Add(r.GetValue(0).ToString());
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Registro.Erro("Busca de arquivos falhou", ex);
            }
            return res;
        }

        // Apps escolhidos automaticamente na primeira execução (se existirem no PC).
        public static List<string> Padroes(List<AppInfo> apps, string[] padroes, int max)
        {
            var res = new List<string>();
            foreach (string p in padroes)
            {
                var achado = apps.FirstOrDefault(a => a.Id.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0
                    || (a.Alvo != null && a.Alvo.EndsWith("\\" + p, StringComparison.OrdinalIgnoreCase)));
                if (achado != null && !res.Contains("app:" + achado.Id)) res.Add("app:" + achado.Id);
                if (res.Count >= max) break;
            }
            return res;
        }
    }
}
