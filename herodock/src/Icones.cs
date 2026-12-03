// Ícones de apps e arquivos, pedidos ao próprio Windows (IShellItemImageFactory),
// com transparência. São carregados numa thread separada para não travar a dock.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Xml;

namespace HeroDock
{
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IShellItemImageFactory
    {
        [PreserveSig]
        int GetImage(Nativo.SIZE size, int flags, out IntPtr phbm);
    }

    internal static class Icones
    {
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHCreateItemFromParsingName(string path, IntPtr pbc,
            [MarshalAs(UnmanagedType.LPStruct)] Guid riid,
            [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory ppv);

        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr h);
        [DllImport("gdi32.dll")] private static extern int GetObject(IntPtr h, int size, ref BITMAP bmp);
        [DllImport("gdi32.dll")] private static extern int GetDIBits(IntPtr hdc, IntPtr hbm, uint start, uint lines, [Out] byte[] bits, ref BITMAPINFOHEADER bmi, uint usage);
        [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr h, IntPtr dc);

        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAP
        {
            public int bmType, bmWidth, bmHeight, bmWidthBytes;
            public ushort bmPlanes, bmBitsPixel;
            public IntPtr bmBits;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAPINFOHEADER
        {
            public uint biSize;
            public int biWidth, biHeight;
            public ushort biPlanes, biBitCount;
            public uint biCompression, biSizeImage;
            public int biXPelsPerMeter, biYPelsPerMeter;
            public uint biClrUsed, biClrImportant;
        }

        private static readonly Guid IID_Fabrica = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b");
        private const int SIIGBF_ICONONLY = 0x4;

        // Precisa rodar numa thread STA.
        // "pacote:<pasta>|<id>" = app da Store: usa o logo sem placa do pacote (ou o do shell, se não achar).
        public static BitmapSource Carregar(string caminho, int tamanho)
        {
            if (string.IsNullOrEmpty(caminho)) return null;
            if (caminho.StartsWith("pacote:"))
            {
                int barra = caminho.IndexOf('|');
                string pasta = caminho.Substring(7, barra - 7);
                string id = caminho.Substring(barra + 1);
                BitmapSource logo = null;
                try { logo = LogoDoPacote(pasta, id, tamanho); }
                catch { }
                return logo ?? Carregar("shell:AppsFolder\\" + id, tamanho);
            }
            IShellItemImageFactory fabrica;
            if (SHCreateItemFromParsingName(caminho, IntPtr.Zero, IID_Fabrica, out fabrica) != 0 || fabrica == null) return null;
            try
            {
                var tam = new Nativo.SIZE();
                tam.cx = tamanho;
                tam.cy = tamanho;
                IntPtr hbm;
                if (fabrica.GetImage(tam, SIIGBF_ICONONLY, out hbm) != 0 || hbm == IntPtr.Zero) return null;
                try { return Converter(hbm); }
                finally { DeleteObject(hbm); }
            }
            finally { Marshal.ReleaseComObject(fabrica); }
        }

        // Lê o AppxManifest.xml, acha o logo da lista de apps (Square44x44Logo) e escolhe a
        // variante "sem placa" (altform-unplated) ou por escala mais próxima do tamanho pedido.
        private static BitmapSource LogoDoPacote(string pasta, string aumid, int tamanho)
        {
            string arqManifesto = Path.Combine(pasta, "AppxManifest.xml");
            if (!File.Exists(arqManifesto)) return null;
            string appId = aumid.Substring(aumid.IndexOf('!') + 1);
            var xml = new XmlDocument();
            xml.Load(arqManifesto);
            string logo = null;
            foreach (XmlElement app in xml.GetElementsByTagName("Application", "*"))
            {
                if (!string.Equals(app.GetAttribute("Id"), appId, StringComparison.OrdinalIgnoreCase)) continue;
                foreach (XmlNode n in app.ChildNodes)
                {
                    var ve = n as XmlElement;
                    if (ve == null || ve.LocalName != "VisualElements") continue;
                    logo = ve.GetAttribute("Square44x44Logo");
                    if (string.IsNullOrEmpty(logo)) logo = ve.GetAttribute("Square30x30Logo");
                }
            }
            if (string.IsNullOrEmpty(logo)) return null;
            logo = logo.Replace('/', '\\');
            string dir = Path.Combine(pasta, Path.GetDirectoryName(logo) ?? "");
            string nomeBase = Path.GetFileNameWithoutExtension(logo);
            string ext = Path.GetExtension(logo);
            if (!Directory.Exists(dir)) return null;

            string melhor = null;
            int melhorClasse = int.MaxValue, melhorTam = 0;
            foreach (string arq in Directory.GetFiles(dir, nomeBase + "*" + ext))
            {
                string nome = Path.GetFileNameWithoutExtension(arq);
                int classe, tam;
                if (nome.Equals(nomeBase, StringComparison.OrdinalIgnoreCase)) { classe = 3; tam = 44; }
                else
                {
                    if (!nome.StartsWith(nomeBase + ".", StringComparison.OrdinalIgnoreCase)) continue;
                    string q = nome.Substring(nomeBase.Length + 1).ToLowerInvariant();
                    if (q.Contains("contrast-") || q.Contains("lightunplated") || q.Contains("theme-light") || q.Contains("colorful")) continue;
                    var mTarget = Regex.Match(q, @"targetsize-(\d+)");
                    var mEscala = Regex.Match(q, @"scale-(\d+)");
                    if (mTarget.Success)
                    {
                        tam = int.Parse(mTarget.Groups[1].Value);
                        classe = q.Contains("altform-unplated") ? 0 : 2;
                    }
                    else if (mEscala.Success)
                    {
                        tam = 44 * int.Parse(mEscala.Groups[1].Value) / 100;
                        classe = 1;
                    }
                    else continue;
                }
                bool trocar;
                if (classe != melhorClasse) trocar = classe < melhorClasse;
                else if (melhorTam >= tamanho) trocar = tam >= tamanho && tam < melhorTam; // o menor que ainda serve
                else trocar = tam > melhorTam;                                              // ou o maior que houver
                if (trocar) { melhor = arq; melhorClasse = classe; melhorTam = tam; }
            }
            if (melhor == null) return null;

            var bi = new BitmapImage();
            bi.BeginInit();
            bi.CacheOption = BitmapCacheOption.OnLoad;
            bi.UriSource = new Uri(melhor);
            if (melhorTam > tamanho * 2) bi.DecodePixelWidth = tamanho * 2;
            bi.EndInit();
            bi.Freeze();
            return bi;
        }

        private static BitmapSource Converter(IntPtr hbm)
        {
            var bmp = new BITMAP();
            GetObject(hbm, Marshal.SizeOf(typeof(BITMAP)), ref bmp);
            int w = bmp.bmWidth;
            int h = Math.Abs(bmp.bmHeight);
            if (w <= 0 || h <= 0) return null;

            var info = new BITMAPINFOHEADER();
            info.biSize = (uint)Marshal.SizeOf(typeof(BITMAPINFOHEADER));
            info.biWidth = w;
            info.biHeight = -h; // de cima para baixo
            info.biPlanes = 1;
            info.biBitCount = 32;

            var px = new byte[w * h * 4];
            IntPtr dc = GetDC(IntPtr.Zero);
            try { GetDIBits(dc, hbm, 0, (uint)h, px, ref info, 0); }
            finally { ReleaseDC(IntPtr.Zero, dc); }

            bool temAlfa = false;
            for (int i = 3; i < px.Length; i += 4)
            {
                if (px[i] != 0) { temAlfa = true; break; }
            }
            if (!temAlfa)
            {
                for (int i = 3; i < px.Length; i += 4) px[i] = 255;
            }

            var img = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, px, w * 4);
            img.Freeze();
            return img;
        }
    }

    // Fila de ícones com cache. Os callbacks sempre rodam na thread da interface.
    internal static class CarregadorIcones
    {
        private class Pedido
        {
            public string Chave;
            public string Caminho;
            public int Tamanho;
            public Action<BitmapSource> Pronto;
        }

        private static readonly BlockingCollection<Pedido> fila = new BlockingCollection<Pedido>();
        private static readonly Dictionary<string, BitmapSource> cache = new Dictionary<string, BitmapSource>();
        private static Dispatcher ui;
        public static bool Sincrono; // usado no modo --previa

        public static void Iniciar(Dispatcher dispatcher)
        {
            ui = dispatcher;
            var t = new Thread(Laco);
            t.SetApartmentState(ApartmentState.STA);
            t.IsBackground = true;
            t.Name = "HeroDock.Icones";
            t.Start();
        }

        public static void Pedir(string caminho, int tamanho, Action<BitmapSource> pronto)
        {
            if (string.IsNullOrEmpty(caminho)) { pronto(null); return; }
            string chave = tamanho + "|" + caminho.ToLowerInvariant();
            BitmapSource b;
            lock (cache)
            {
                if (cache.TryGetValue(chave, out b)) { pronto(b); return; }
            }
            if (Sincrono || ui == null)
            {
                b = CarregarSeguro(caminho, tamanho);
                lock (cache) cache[chave] = b;
                pronto(b);
                return;
            }
            var p = new Pedido();
            p.Chave = chave;
            p.Caminho = caminho;
            p.Tamanho = tamanho;
            p.Pronto = pronto;
            fila.Add(p);
        }

        private static BitmapSource CarregarSeguro(string caminho, int tamanho)
        {
            try { return Icones.Carregar(caminho, tamanho); }
            catch { return null; }
        }

        private static void Laco()
        {
            foreach (var p in fila.GetConsumingEnumerable())
            {
                BitmapSource b;
                bool emCache;
                lock (cache) emCache = cache.TryGetValue(p.Chave, out b);
                if (!emCache)
                {
                    b = CarregarSeguro(p.Caminho, p.Tamanho);
                    lock (cache) cache[p.Chave] = b;
                }
                var pronto = p.Pronto;
                var img = b;
                ui.BeginInvoke(new Action(delegate { pronto(img); }), DispatcherPriority.Background);
            }
        }
    }
}
