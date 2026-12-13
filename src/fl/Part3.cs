using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace FileOpenTracker
{

    internal class PreviewData
    {
        public Bitmap Image;
        public string Title = "";
        public string[] Meta = new string[0];
        public string Body = "";
        public string Head = "";
    }

    internal static class PreviewBuilder
    {
        private static readonly string[] TextExt = new string[]
        {
            ".txt", ".md", ".csv", ".log", ".json", ".xml", ".ini", ".cs", ".js", ".ts",
            ".py", ".java", ".c", ".cpp", ".h", ".html", ".htm", ".css", ".bat", ".ps1", ".srt"
        };

        private static readonly string[] ImageExt = new string[]
        {
            ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp", ".tif", ".tiff"
        };

        public static PreviewData Build(string path)
        {
            PreviewData d = new PreviewData();
            d.Title = Path.GetFileName(path);
            if (d.Title.Length == 0) d.Title = path;
            string ext = Path.GetExtension(path).ToLowerInvariant();
            d.Head = ext.Length > 1 ? ext.Substring(1).ToUpperInvariant() + " 文件" : "文件";

            try
            {
                FileInfo fi = new FileInfo(path);
                if (!fi.Exists)
                {
                    d.Body = "源文件已不存在（可能已被删除或移动）。";
                    d.Meta = new string[] { d.Head, "", path };
                    return d;
                }
                d.Meta = new string[]
                {
                    d.Head + " · " + SizeText(fi.Length),
                    "修改 " + fi.LastWriteTime.ToString("yyyy-MM-dd HH:mm"),
                    path
                };
                long size = fi.Length;

                if (size <= 32L * 1024 * 1024)
                {
                    if (Array.IndexOf(ImageExt, ext) >= 0)
                    {
                        try
                        {
                            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                            using (Image img = Image.FromStream(fs))
                            {
                                d.Image = Scale(img, 260, 170);
                            }
                        }
                        catch { }
                    }
                    if (d.Image == null)
                    {
                        d.Image = ShellThumb(path, 260, 170);
                        if (d.Image != null && IsBlank(d.Image))
                        {
                            d.Image.Dispose();
                            d.Image = null;
                        }
                    }
                    if (d.Image == null)
                    {
                        d.Image = AssociatedIcon(path);
                    }
                }

                if (Array.IndexOf(TextExt, ext) >= 0 && size <= 4L * 1024 * 1024)
                {
                    try
                    {
                        using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read,
                                   FileShare.ReadWrite | FileShare.Delete))
                        using (StreamReader sr = new StreamReader(fs, Encoding.UTF8, true))
                        {
                            char[] buf = new char[1200];
                            int n = sr.Read(buf, 0, buf.Length);
                            d.Body = new string(buf, 0, n);
                        }
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                d.Body = "无法读取：" + ex.Message;
            }
            return d;
        }

        private static string SizeText(long n)
        {
            if (n < 1024) return n + " B";
            if (n < 1024 * 1024) return (n / 1024.0).ToString("0.0") + " KB";
            if (n < 1024L * 1024 * 1024) return (n / 1024.0 / 1024.0).ToString("0.0") + " MB";
            return (n / 1024.0 / 1024.0 / 1024.0).ToString("0.0") + " GB";
        }

        // 有些套件（尤其 Office）对没存过缩略图的文档会返回一张纯白页面，
        // 看起来比图标还糟，这里判定为无效并退回图标
        private static bool IsBlank(Bitmap bmp)
        {
            int light = 0, total = 0;
            int stepX = Math.Max(1, bmp.Width / 16);
            int stepY = Math.Max(1, bmp.Height / 16);
            for (int y = 0; y < bmp.Height; y += stepY)
            {
                for (int x = 0; x < bmp.Width; x += stepX)
                {
                    Color c = bmp.GetPixel(x, y);
                    int lum = (c.R * 299 + c.G * 587 + c.B * 114) / 1000;
                    if (lum > 246) light++;
                    total++;
                }
            }
            return total > 0 && light >= (int)(total * 0.97);
        }

        // 没有缩略图时退回系统关联图标（装了 WPS 就是 WPS 的彩色图标，装了 Office 就是 Office 的）
        private static Bitmap AssociatedIcon(string path)
        {
            try
            {
                using (Icon ic = Icon.ExtractAssociatedIcon(path))
                {
                    if (ic == null) return null;
                    return Scale(ic.ToBitmap(), 96, 96);
                }
            }
            catch { return null; }
        }

        private static Bitmap Scale(Image img, int maxW, int maxH)
        {
            double k = Math.Min((double)maxW / img.Width, (double)maxH / img.Height);
            if (k > 1) k = 1;
            int w = Math.Max(1, (int)(img.Width * k));
            int h = Math.Max(1, (int)(img.Height * k));
            Bitmap bmp = new Bitmap(w, h);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(img, 0, 0, w, h);
            }
            return bmp;
        }

        // ---- 系统缩略图（Office / PDF / 视频等，走资源管理器同一套 provider） ----
        [StructLayout(LayoutKind.Sequential)]
        private struct SIZE { public int cx; public int cy; }

        [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"),
         InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItemImageFactory
        {
            void GetImage(SIZE size, int flags, out IntPtr phbm);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        private static extern void SHCreateItemFromParsingName(
            [MarshalAs(UnmanagedType.LPWStr)] string pszPath,
            IntPtr pbc,
            [MarshalAs(UnmanagedType.LPStruct)] Guid riid,
            [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory ppv);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        private static Bitmap ShellThumb(string path, int w, int h)
        {
            IShellItemImageFactory factory = null;
            IntPtr hbm = IntPtr.Zero;
            try
            {
                Guid iid = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b");
                SHCreateItemFromParsingName(path, IntPtr.Zero, iid, out factory);
                SIZE sz;
                sz.cx = w;
                sz.cy = h;
                factory.GetImage(sz, 0x8, out hbm);   // SIIGBF_THUMBNAILONLY
                if (hbm == IntPtr.Zero) return null;
                Bitmap bmp = Bitmap.FromHbitmap(hbm);
                DeleteObject(hbm);
                hbm = IntPtr.Zero;
                return bmp;
            }
            catch
            {
                if (hbm != IntPtr.Zero) { try { DeleteObject(hbm); } catch { } }
                return null;
            }
            finally
            {
                if (factory != null) { try { Marshal.ReleaseComObject(factory); } catch { } }
            }
        }
    }

    internal class PreviewPane : Control
    {
        private PreviewData data = new PreviewData();
        private string hint = "选中一条记录查看预览";

        public PreviewPane()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
        }

        public void Clear(string text)
        {
            hint = text;
            SetData(new PreviewData());
            Invalidate();
        }

        public void SetData(PreviewData d)
        {
            Bitmap old = data != null ? data.Image : null;
            data = d;
            if (old != null && old != d.Image) { try { old.Dispose(); } catch { } }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Gfx.Setup(g);
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillRectangle(b, ClientRectangle);
            using (Pen pen = new Pen(Theme.Divider)) g.DrawLine(pen, 0, 0, 0, Height);

            int pad = 12;
            int w = Width - pad * 2;
            if (w < 40) return;
            int y = pad;

            if (data.Image != null)
            {
                Rectangle box = new Rectangle(pad, y, w, 170);
                Rectangle fit = Fit(data.Image.Width, data.Image.Height, box);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(250, 250, 250))) g.FillRectangle(b, box);
                using (Pen pen = new Pen(Theme.Border)) g.DrawRectangle(pen, box.X, box.Y, box.Width - 1, box.Height - 1);
                g.DrawImage(data.Image, fit);
                y = box.Bottom + 12;
            }
            else if (data.Title.Length > 0)
            {
                TextRenderer.DrawText(g, "\uE7C3", Theme.FontGlyph, new Rectangle(pad, y, w, 40),
                    Color.FromArgb(200, 205, 215), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                y += 48;
            }

            if (data.Title.Length == 0)
            {
                TextRenderer.DrawText(g, hint, Theme.FontSmall, new Rectangle(pad, pad, w, Height - pad * 2),
                    Theme.TextDim, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak);
                return;
            }

            Size ts = TextRenderer.MeasureText(g, data.Title, Theme.FontBase, new Size(w, 60),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, data.Title, Theme.FontBase, new Rectangle(pad, y, w, Math.Min(ts.Height, 44)),
                Theme.Text, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            y += Math.Min(ts.Height, 44) + 6;

            foreach (string m in data.Meta)
            {
                if (y > Height - 20) break;
                if (m.Length == 0) { y += 6; continue; }
                Size ms = TextRenderer.MeasureText(g, m, Theme.FontSmall, new Size(w, 200),
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, m, Theme.FontSmall, new Rectangle(pad, y, w, ms.Height),
                    Theme.TextDim, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                y += ms.Height + 4;
            }

            if (data.Body.Length > 0 && y < Height - 30)
            {
                y += 6;
                using (Pen pen = new Pen(Theme.Divider)) g.DrawLine(pen, pad, y - 4, Width - pad, y - 4);
                Rectangle bodyRect = new Rectangle(pad, y, w, Height - y - pad);
                TextRenderer.DrawText(g, data.Body, Theme.FontSmall, bodyRect, Theme.TextDim,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak |
                    TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }
        }

        private static Rectangle Fit(int iw, int ih, Rectangle box)
        {
            double k = Math.Min((double)box.Width / iw, (double)box.Height / ih);
            int w = Math.Max(1, (int)(iw * k));
            int h = Math.Max(1, (int)(ih * k));
            return new Rectangle(box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h);
        }
    }

    internal static class FileIcons
    {
        private const uint SHGFI_ICON = 0x100;
        private const uint SHGFI_SMALLICON = 0x1;
        private const uint SHGFI_USEFILEATTRIBUTES = 0x10;
        private const uint FILE_ATTRIBUTE_NORMAL = 0x80;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string szTypeName;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes,
            ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr hIcon);

        private static Dictionary<string, Bitmap> cache = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        private static object gate = new object();

        // 只按扩展名取图标：文件删了也能出图，WPS/Office 的彩色图标就来自这里
        public static Bitmap Get(string ext)
        {
            if (ext == null) ext = "";
            ext = ext.ToLowerInvariant();
            if (ext.Length > 1 && ext[0] != '.') ext = "." + ext;
            lock (gate)
            {
                Bitmap bmp;
                if (cache.TryGetValue(ext, out bmp)) return bmp;
                bmp = Load(ext);
                cache[ext] = bmp;
                return bmp;
            }
        }

        private static Bitmap Load(string ext)
        {
            try
            {
                string fake = "x" + (ext.Length > 1 ? ext : ".dat");
                SHFILEINFO info = new SHFILEINFO();
                IntPtr ok = SHGetFileInfo(fake, FILE_ATTRIBUTE_NORMAL, ref info,
                    (uint)Marshal.SizeOf(typeof(SHFILEINFO)),
                    SHGFI_ICON | SHGFI_SMALLICON | SHGFI_USEFILEATTRIBUTES);
                if (ok == IntPtr.Zero || info.hIcon == IntPtr.Zero) return null;
                Bitmap bmp = new Bitmap(16, 16);
                using (Icon ic = Icon.FromHandle(info.hIcon))
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawIcon(ic, new Rectangle(0, 0, 16, 16));
                }
                DestroyIcon(info.hIcon);
                return bmp;
            }
            catch { return null; }
        }
    }
}
