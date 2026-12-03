// Janelas abertas (as mesmas que apareceriam na barra de tarefas) e o estado da
// dock: apps fixados + apps abertos, qual está em foco e qual pede atenção.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace HeroDock
{
    internal class InfoJanela
    {
        public IntPtr Hwnd;
        public string Titulo;
        public string Exe;
        public string Aumid; // identificador do app definido pela própria janela (se houver)
    }

    internal class ItemDock
    {
        public string Chave; // "app:<id>" ou "exe:<caminho>"
        public string Nome;
        public AppInfo App;
        public string Exe;
        public bool Fixado;
        public bool Ativo;
        public bool Atencao;
        public List<InfoJanela> Janelas = new List<InfoJanela>();

        public bool Rodando { get { return Janelas.Count > 0; } }

        public string CaminhoIcone
        {
            get { return App != null ? App.CaminhoIcone : Exe; }
        }

        public void Abrir()
        {
            if (App != null) App.Abrir();
            else if (!string.IsNullOrEmpty(Exe)) Catalogo.Executar(Exe, null);
        }
    }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint c);
        [PreserveSig] int GetAt(uint i, out PROPERTYKEY key);
        [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT pv);
        [PreserveSig] int SetValue(ref PROPERTYKEY key, ref PROPVARIANT pv);
        [PreserveSig] int Commit();
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PROPERTYKEY
    {
        public Guid fmtid;
        public uint pid;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PROPVARIANT
    {
        public ushort vt;
        public ushort r1, r2, r3;
        public IntPtr p;
        public IntPtr p2;
    }

    internal static class Janelas
    {
        [DllImport("shell32.dll")]
        private static extern int SHGetPropertyStoreForWindow(IntPtr hwnd, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore store);

        [DllImport("ole32.dll")]
        private static extern int PropVariantClear(ref PROPVARIANT pv);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetApplicationUserModelId(IntPtr processo, ref uint tamanho, StringBuilder id);

        private static Guid IID_IPropertyStore = new Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99");
        private static PROPERTYKEY PKEY_AppUserModel_ID = NovaChave("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3", 5);

        private static PROPERTYKEY NovaChave(string g, uint pid)
        {
            var k = new PROPERTYKEY();
            k.fmtid = new Guid(g);
            k.pid = pid;
            return k;
        }

        private static readonly Dictionary<IntPtr, InfoJanela> cache = new Dictionary<IntPtr, InfoJanela>();
        private static readonly HashSet<string> ClassesIgnoradas = new HashSet<string>
        {
            "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow"
        };

        public static bool Elegivel(IntPtr h)
        {
            if (!Nativo.IsWindowVisible(h)) return false;
            long ex = Nativo.EstiloEx(h);
            bool appWindow = (ex & Nativo.WS_EX_APPWINDOW) != 0;
            if (Nativo.GetWindow(h, Nativo.GW_OWNER) != IntPtr.Zero && !appWindow) return false;
            if ((ex & Nativo.WS_EX_TOOLWINDOW) != 0 && !appWindow) return false;
            if ((ex & Nativo.WS_EX_NOACTIVATE) != 0 && !appWindow) return false;
            if (Nativo.GetWindowTextLength(h) == 0) return false;
            if (Nativo.Oculta(h)) return false;
            if (ClassesIgnoradas.Contains(Nativo.Classe(h))) return false;
            return true;
        }

        public static List<InfoJanela> Listar(ICollection<IntPtr> ignorar)
        {
            var lista = new List<InfoJanela>();
            var vivas = new HashSet<IntPtr>();
            Nativo.EnumWindows(delegate (IntPtr h, IntPtr l)
            {
                if (ignorar.Contains(h) || !Elegivel(h)) return true;
                vivas.Add(h);
                InfoJanela j;
                if (!cache.TryGetValue(h, out j))
                {
                    j = new InfoJanela();
                    j.Hwnd = h;
                    uint pid;
                    Nativo.GetWindowThreadProcessId(h, out pid);
                    j.Exe = Nativo.CaminhoDoProcesso(pid);
                    j.Aumid = LerAumid(h) ?? AumidDoProcesso(pid);
                    if (j.Aumid == null && j.Exe.EndsWith("\\explorer.exe", StringComparison.OrdinalIgnoreCase))
                        j.Aumid = "Microsoft.Windows.Explorer";
                    cache[h] = j;
                }
                j.Titulo = Nativo.Titulo(h);
                lista.Add(j);
                return true;
            }, IntPtr.Zero);

            foreach (var morta in cache.Keys.Where(k => !vivas.Contains(k)).ToList()) cache.Remove(morta);
            return lista;
        }

        private static string LerAumid(IntPtr h)
        {
            IPropertyStore loja;
            if (SHGetPropertyStoreForWindow(h, ref IID_IPropertyStore, out loja) != 0 || loja == null) return null;
            try
            {
                PROPVARIANT pv;
                if (loja.GetValue(ref PKEY_AppUserModel_ID, out pv) != 0) return null;
                try
                {
                    return pv.vt == 31 /* VT_LPWSTR */ && pv.p != IntPtr.Zero ? Marshal.PtrToStringUni(pv.p) : null;
                }
                finally { PropVariantClear(ref pv); }
            }
            catch { return null; }
            finally { Marshal.ReleaseComObject(loja); }
        }

        // Apps empacotados (Store, ex.: WhatsApp) têm o ID no processo, não na janela.
        private static string AumidDoProcesso(uint pid)
        {
            IntPtr hp = Nativo.OpenProcess(0x1000 /* PROCESS_QUERY_LIMITED_INFORMATION */, false, pid);
            if (hp == IntPtr.Zero) return null;
            try
            {
                uint tam = 256;
                var sb = new StringBuilder((int)tam);
                return GetApplicationUserModelId(hp, ref tam, sb) == 0 && sb.Length > 0 ? sb.ToString() : null;
            }
            catch { return null; }
            finally { Nativo.CloseHandle(hp); }
        }

        public static string NomeDoExe(string exe)
        {
            try
            {
                var info = FileVersionInfo.GetVersionInfo(exe);
                if (!string.IsNullOrWhiteSpace(info.FileDescription)) return info.FileDescription.Trim();
            }
            catch { }
            return Path.GetFileNameWithoutExtension(exe);
        }
    }

    internal class Estado
    {
        public List<AppInfo> Apps = new List<AppInfo>();
        public List<ItemDock> Itens = new List<ItemDock>();
        public readonly HashSet<IntPtr> MinhasJanelas = new HashSet<IntPtr>();
        public event Action Mudou;

        private Dictionary<string, AppInfo> porId = new Dictionary<string, AppInfo>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, AppInfo> porAlvo = new Dictionary<string, AppInfo>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, List<AppInfo>> porNomeExe = new Dictionary<string, List<AppInfo>>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<IntPtr> atencao = new HashSet<IntPtr>();
        private string assinatura = "";

        public void DefinirApps(List<AppInfo> apps)
        {
            Apps = apps;
            porId = new Dictionary<string, AppInfo>(StringComparer.OrdinalIgnoreCase);
            porAlvo = new Dictionary<string, AppInfo>(StringComparer.OrdinalIgnoreCase);
            porNomeExe = new Dictionary<string, List<AppInfo>>(StringComparer.OrdinalIgnoreCase);
            foreach (var a in apps)
            {
                porId[a.Id] = a;
                if (a.Alvo == null) continue;
                if (!porAlvo.ContainsKey(a.Alvo)) porAlvo[a.Alvo] = a;
                string nome = Path.GetFileName(a.Alvo);
                List<AppInfo> l;
                if (!porNomeExe.TryGetValue(nome, out l)) porNomeExe[nome] = l = new List<AppInfo>();
                l.Add(a);
            }
        }

        public AppInfo AppPorId(string id)
        {
            AppInfo a;
            return porId.TryGetValue(id, out a) ? a : null;
        }

        public void MarcarAtencao(IntPtr h) { atencao.Add(h); }

        // App do catálogo que corresponde a uma janela: primeiro pelo AUMID, depois pelo .exe.
        private AppInfo AppDaJanela(InfoJanela j)
        {
            AppInfo a;
            if (j.Aumid != null && porId.TryGetValue(j.Aumid, out a)) return a;
            if (string.IsNullOrEmpty(j.Exe)) return null;
            if (porAlvo.TryGetValue(j.Exe, out a)) return a;
            // Ex.: atalho para "Docker Desktop.exe" e janela de "frontend\Docker Desktop.exe".
            List<AppInfo> mesmos;
            if (porNomeExe.TryGetValue(Path.GetFileName(j.Exe), out mesmos))
            {
                foreach (var m in mesmos)
                {
                    string pasta = Path.GetDirectoryName(m.Alvo) + "\\";
                    if (j.Exe.StartsWith(pasta, StringComparison.OrdinalIgnoreCase)) return m;
                }
            }
            return null;
        }

        private static bool Combina(ItemDock it, InfoJanela j, AppInfo app)
        {
            if (it.App != null && app != null) return string.Equals(it.App.Id, app.Id, StringComparison.OrdinalIgnoreCase);
            string alvo = it.App != null ? it.App.Alvo : it.Exe;
            return !string.IsNullOrEmpty(alvo) && string.Equals(alvo, j.Exe, StringComparison.OrdinalIgnoreCase);
        }

        public ItemDock CriarItem(string chave)
        {
            var it = new ItemDock();
            it.Chave = chave;
            if (chave.StartsWith("app:"))
            {
                string id = chave.Substring(4);
                it.App = AppPorId(id);
                if (it.App == null)
                {
                    // Catálogo ainda carregando (ou app removido): usa o id mesmo assim.
                    it.App = new AppInfo();
                    it.App.Id = id;
                    it.App.Nome = id;
                    it.App.Alvo = Catalogo.ResolverCaminho(id);
                }
                it.Nome = it.App.Nome;
            }
            else if (chave.StartsWith("exe:"))
            {
                it.Exe = chave.Substring(4);
                it.Nome = Janelas.NomeDoExe(it.Exe);
            }
            else return null;
            return it;
        }

        public void Atualizar(bool forcar)
        {
            var janelas = Janelas.Listar(MinhasJanelas);
            IntPtr frente = Nativo.GetForegroundWindow();
            atencao.Remove(frente);
            atencao.RemoveWhere(h => !Nativo.IsWindow(h));

            var novos = new List<ItemDock>();
            var porChave = new Dictionary<string, ItemDock>(StringComparer.OrdinalIgnoreCase);
            foreach (string chave in Config.Dock)
            {
                if (porChave.ContainsKey(chave)) continue;
                var it = CriarItem(chave);
                if (it == null) continue;
                it.Fixado = true;
                novos.Add(it);
                porChave[chave] = it;
            }

            foreach (var j in janelas)
            {
                AppInfo app = AppDaJanela(j);
                ItemDock dono = null;
                foreach (var it in novos)
                {
                    if (Combina(it, j, app)) { dono = it; break; }
                }
                if (dono == null)
                {
                    string chave = app != null ? "app:" + app.Id : "exe:" + j.Exe;
                    if (!porChave.TryGetValue(chave, out dono))
                    {
                        dono = new ItemDock();
                        dono.Chave = chave;
                        dono.App = app;
                        dono.Exe = j.Exe;
                        dono.Nome = app != null ? app.Nome : Janelas.NomeDoExe(j.Exe);
                        novos.Add(dono);
                        porChave[chave] = dono;
                    }
                }
                dono.Janelas.Add(j);
                if (j.Hwnd == frente) dono.Ativo = true;
                if (atencao.Contains(j.Hwnd)) dono.Atencao = true;
            }

            string sig = string.Join("|", novos.Select(i =>
                i.Chave + ":" + i.Nome + ":" + (i.Fixado ? 1 : 0) + ":" + (i.Ativo ? 1 : 0) + ":" + (i.Atencao ? 1 : 0) + ":" +
                string.Join(",", i.Janelas.Select(x => x.Hwnd.ToInt64().ToString()))));
            Itens = novos;
            if (forcar || sig != assinatura)
            {
                assinatura = sig;
                if (Mudou != null) Mudou();
            }
        }

        public bool EstaFixadoNaDock(ItemDock it) { return Config.Dock.Contains(it.Chave); }

        public string ChaveParaFixar(ItemDock it)
        {
            if (it.App != null) return "app:" + it.App.Id;
            return "exe:" + it.Exe;
        }
    }
}
