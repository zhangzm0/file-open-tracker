using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace FileOpenTracker
{
    internal static class Theme
    {
        public static Color Bg = Color.FromArgb(243, 243, 243);
        public static Color Surface = Color.FromArgb(250, 250, 250);
        public static Color Card = Color.White;
        public static Color Border = Color.FromArgb(226, 226, 226);
        public static Color Divider = Color.FromArgb(237, 237, 237);
        public static Color Text = Color.FromArgb(26, 26, 26);
        public static Color TextDim = Color.FromArgb(96, 96, 96);
        public static Color Accent = Color.FromArgb(15, 108, 189);
        public static Color AccentHover = Color.FromArgb(17, 94, 163);
        public static Color AccentDim = Color.FromArgb(235, 243, 252);
        public static Color ListSel = Color.FromArgb(204, 232, 255);
        public static Color HeaderBg = Color.FromArgb(250, 250, 250);
        public static Color Hover = Color.FromArgb(245, 245, 245);
        public static Font FontBase;
        public static Font FontSmall;
        public static Font FontTitle;
        public static Font FontNumber;
        public static Font FontGlyph;

        static Theme()
        {
            FontBase = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
            FontSmall = new Font(FontBase.FontFamily, 8.5f);
            FontTitle = new Font(FontBase.FontFamily, 11.5f, FontStyle.Bold);
            FontNumber = new Font(FontBase.FontFamily, 19f, FontStyle.Bold);
            FontGlyph = new Font("Segoe MDL2 Assets", 11f);
        }
    }

    internal static class Gfx
    {
        public static GraphicsPath Round(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            if (radius <= 0) { p.AddRectangle(r); return p; }
            int d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d - 1, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d - 1, r.Bottom - d - 1, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d - 1, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Setup(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        }
    }

    internal class FluentButton : Button
    {
        public bool Primary;
        public bool Ghost;
        private bool hover;
        private bool down;

        public FluentButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Font = Theme.FontBase;
            Cursor = Cursors.Hand;
            Height = 34;
            BackColor = Theme.Card;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Gfx.Setup(g);
            using (SolidBrush bg = new SolidBrush(BackColor)) g.FillRectangle(bg, ClientRectangle);

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill;
            Color border = Color.Empty;
            Color fg = Theme.Text;
            if (Primary)
            {
                fill = down ? Color.FromArgb(12, 80, 140) : (hover ? Theme.AccentHover : Theme.Accent);
                fg = Color.White;
            }
            else if (Ghost)
            {
                fill = down ? Color.FromArgb(226, 226, 226) : (hover ? Color.FromArgb(232, 232, 232) : BackColor);
                fg = Theme.Text;
            }
            else
            {
                fill = down ? Color.FromArgb(232, 232, 232) : (hover ? Theme.Hover : Theme.Card);
                border = Theme.Border;
            }
            using (GraphicsPath p = Gfx.Round(r, 6))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
                if (border != Color.Empty)
                    using (Pen pen = new Pen(border)) g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    internal class FluentToggle : Control
    {
        private bool on;
        public event EventHandler CheckedChanged;

        public FluentToggle()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(44, 24);
            Cursor = Cursors.Hand;
            BackColor = Theme.Card;
        }

        public bool Checked
        {
            get { return on; }
            set
            {
                if (on == value) return;
                on = value;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        public void PerformClick() { OnClick(EventArgs.Empty); }

        protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Gfx.Setup(g);
            using (SolidBrush bg = new SolidBrush(BackColor)) g.FillRectangle(bg, ClientRectangle);

            int h = Math.Max(16, Height - 8);
            int y = (Height - h) / 2;
            Rectangle track = new Rectangle(0, y, Width - 2, h);
            using (GraphicsPath p = Gfx.Round(track, h / 2))
            using (SolidBrush b = new SolidBrush(on ? Theme.Accent : Color.FromArgb(200, 200, 200))) g.FillPath(b, p);

            int knob = Math.Max(10, h - 8);
            int kx = on ? (track.Right - knob - 4) : (track.X + 4);
            using (SolidBrush w = new SolidBrush(Color.White))
                g.FillEllipse(w, kx, track.Y + (h - knob) / 2, knob, knob);
        }
    }

    internal class Card : Panel
    {
        public Card()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Gfx.Setup(g);
            using (SolidBrush bg = new SolidBrush(Theme.Bg)) g.FillRectangle(bg, ClientRectangle);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Gfx.Round(r, 8))
            {
                using (SolidBrush b = new SolidBrush(Theme.Card)) g.FillPath(b, p);
                using (Pen pen = new Pen(Theme.Border)) g.DrawPath(pen, p);
            }
            base.OnPaint(e);
        }
    }

    internal class NavRail : Control
    {
        private string[] texts = new string[0];
        private string[] glyphs = new string[0];
        private int selected;
        private int hover = -1;

        public event EventHandler SelectedIndexChanged;

        public NavRail()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface;
            Width = 204;
        }

        public int SelectedIndex
        {
            get { return selected; }
            set { selected = value; Invalidate(); }
        }

        public void SetItems(string[] t, string[] g) { texts = t; glyphs = g; Invalidate(); }

        private Rectangle ItemRect(int i) { return new Rectangle(12, 96 + i * 46, Width - 24, 40); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = -1;
            for (int i = 0; i < texts.Length; i++) if (ItemRect(i).Contains(e.Location)) idx = i;
            if (idx != hover) { hover = idx; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            for (int i = 0; i < texts.Length; i++)
            {
                if (ItemRect(i).Contains(e.Location) && i != selected)
                {
                    selected = i;
                    Invalidate();
                    if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                    break;
                }
            }
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Gfx.Setup(g);
            using (SolidBrush bg = new SolidBrush(Theme.Surface)) g.FillRectangle(bg, ClientRectangle);
            using (Pen pen = new Pen(Theme.Border)) g.DrawLine(pen, Width - 1, 0, Width - 1, Height);

            TextRenderer.DrawText(g, "文件打开记录", Theme.FontTitle, new Rectangle(18, 22, Width - 24, 24),
                Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, "教学一体机 · 访问留痕", Theme.FontSmall, new Rectangle(18, 48, Width - 24, 18),
                Theme.TextDim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            for (int i = 0; i < texts.Length; i++)
            {
                Rectangle r = ItemRect(i);
                bool sel = (i == selected);
                if (sel || i == hover)
                {
                    using (GraphicsPath p = Gfx.Round(r, 6))
                    using (SolidBrush b = new SolidBrush(sel ? Theme.AccentDim : Theme.Hover)) g.FillPath(b, p);
                }
                Color fg = sel ? Theme.Accent : Theme.Text;
                TextRenderer.DrawText(g, glyphs[i], Theme.FontGlyph, new Rectangle(r.X + 12, r.Y, 24, r.Height),
                    fg, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, texts[i], Theme.FontBase, new Rectangle(r.X + 42, r.Y, r.Width - 48, r.Height),
                    fg, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            }
        }
    }

    internal class Options
    {
        public string SourceDir;
        public string LogDir;
        public bool Once;
        public bool Tray;
        public bool Viewer;
        public bool Install;
        public string Thumb;
        public int Page = -1;
        public string ResultPath;
        public string ShotPath;
        public string UsbSim;
        public int Sort = -1;
        public string ArchiveSim;

        public static Options Parse(string[] args)
        {
            Options o = new Options();
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].ToLowerInvariant();
                string v = (i + 1 < args.Length) ? args[i + 1] : null;
                if (a == "--source") { o.SourceDir = v; i++; }
                else if (a == "--log") { o.LogDir = v; i++; }
                else if (a == "--once") o.Once = true;
                else if (a == "--tray") o.Tray = true;
                else if (a == "--viewer") o.Viewer = true;
                else if (a == "--install") o.Install = true;
                else if (a == "--thumb" && i + 1 < args.Length) o.Thumb = args[++i];
                else if (a == "--result") { o.ResultPath = v; i++; }
                else if (a == "--screenshot") { o.ShotPath = v; i++; }
                else if (a == "--page") { int p; if (int.TryParse(v, out p)) o.Page = p; i++; }
                else if (a == "--usb-sim") { o.UsbSim = v; i++; }
                else if (a == "--sort") { int n; if (int.TryParse(v, out n)) o.Sort = n; i++; }
                else if (a == "--archive-sim") { o.ArchiveSim = v; i++; }
            }
            return o;
        }
    }

    internal static class Paths
    {
        public static string RecentDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Microsoft\\Windows\\Recent"); }
        }

        public static string JumpDir { get { return Path.Combine(RecentDir, "AutomaticDestinations"); } }

        public static string DefaultLogDir()
        {
            try
            {
                foreach (DriveInfo d in DriveInfo.GetDrives())
                    if (d.DriveType == DriveType.Fixed && d.IsReady && string.Equals(d.Name, "D:\\", StringComparison.OrdinalIgnoreCase))
                        return "D:\\打开记录";
            }
            catch { }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "打开记录");
        }

        public static string ConfigDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FileOpenTracker"); }
        }
    }

    internal class Config
    {
        public string LogDir = "";
        public bool Paused;
        public bool IncludeJumpLists = true;
        public bool OnlyDocs = true;
        public bool AutoCopyUsb;
        public bool Quiet;
        public int UsbMaxMB = 200;
        public int Interval = 20;

        public static string FilePath { get { return Path.Combine(Paths.ConfigDir, "config.ini"); } }

        public static Config Load()
        {
            Config c = new Config();
            try
            {
                if (File.Exists(FilePath))
                {
                    foreach (string line in File.ReadAllLines(FilePath, Encoding.UTF8))
                    {
                        int i = line.IndexOf('=');
                        if (i <= 0) continue;
                        string k = line.Substring(0, i).Trim().ToLowerInvariant();
                        string v = line.Substring(i + 1).Trim();
                        if (k == "logdir") c.LogDir = v;
                        else if (k == "paused") c.Paused = (v == "1");
                        else if (k == "includejumplists") c.IncludeJumpLists = (v != "0");
                        else if (k == "onlydocs") c.OnlyDocs = (v != "0");
                        else if (k == "autocopyusb") c.AutoCopyUsb = (v == "1");
                        else if (k == "quiet") c.Quiet = (v == "1");
                        else if (k == "usbmaxmb") { int n; if (int.TryParse(v, out n)) c.UsbMaxMB = n; }
                        else if (k == "interval") { int n; if (int.TryParse(v, out n) && n >= 5 && n <= 3600) c.Interval = n; }
                    }
                }
            }
            catch { }
            if (string.IsNullOrEmpty(c.LogDir)) c.LogDir = Paths.DefaultLogDir();
            return c;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Paths.ConfigDir);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("logdir=" + LogDir);
                sb.AppendLine("paused=" + (Paused ? "1" : "0"));
                sb.AppendLine("includejumplists=" + (IncludeJumpLists ? "1" : "0"));
                sb.AppendLine("onlydocs=" + (OnlyDocs ? "1" : "0"));
                sb.AppendLine("autocopyusb=" + (AutoCopyUsb ? "1" : "0"));
                sb.AppendLine("quiet=" + (Quiet ? "1" : "0"));
                sb.AppendLine("usbmaxmb=" + UsbMaxMB);
                sb.AppendLine("interval=" + Interval);
                File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(true));
            }
            catch { }
        }
    }

    internal static class Hashing
    {
        public static string Fnv(string s)
        {
            uint h = 2166136261;
            for (int i = 0; i < s.Length; i++)
            {
                h ^= (byte)(s[i] & 0xFF); h *= 16777619;
                h ^= (byte)(s[i] >> 8); h *= 16777619;
            }
            return h.ToString("x8");
        }
    }

    internal class Rec
    {
        public DateTime Time;      // 最后一次打开
        public DateTime Created;   // 第一次打开（.lnk 创建时间）
        public string Name;
        public string Path;
        public string Source;
    }

    internal class State
    {
        public Dictionary<string, long> LinkTicks = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, long> JumpTicks = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> JumpSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> JumpBase = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> RecentKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private string path;
        private bool dirty;

        public static State Load(string file)
        {
            State s = new State();
            s.path = file;
            try
            {
                if (!File.Exists(file)) return s;
                foreach (string line in File.ReadAllLines(file, Encoding.UTF8))
                {
                    string[] f = line.Split('\t');
                    if (f.Length < 2) continue;
                    if (f[0] == "t" && f.Length >= 3) { long t; if (long.TryParse(f[2], out t)) s.LinkTicks[f[1]] = t; }
                    else if (f[0] == "j" && f.Length >= 3) s.JumpSeen.Add(f[1] + "\t" + f[2]);
                    else if (f[0] == "b" && f.Length >= 2) s.JumpBase.Add(f[1]);
                    else if (f[0] == "k" && f.Length >= 3) s.RecentKeys.Add(f[1] + "\t" + f[2]);
                    else if (f[0] == "m" && f.Length >= 3) { long t; if (long.TryParse(f[2], out t)) s.JumpTicks[f[1]] = t; }
                }
            }
            catch { }
            return s;
        }

        public void Touch() { dirty = true; }

        public void Save()
        {
            if (!dirty || string.IsNullOrEmpty(path)) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                StringBuilder sb = new StringBuilder();
                foreach (KeyValuePair<string, long> kv in LinkTicks) sb.Append("t\t").Append(kv.Key).Append('\t').Append(kv.Value).Append('\n');
                foreach (KeyValuePair<string, long> kv in JumpTicks) sb.Append("m\t").Append(kv.Key).Append('\t').Append(kv.Value).Append('\n');
                foreach (string b in JumpBase) sb.Append("b\t").Append(b).Append('\n');
                foreach (string j in JumpSeen) sb.Append("j\t").Append(j).Append('\n');
                foreach (string k in RecentKeys) sb.Append("k\t").Append(k).Append('\n');
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
                dirty = false;
            }
            catch { }
        }
    }

    internal static class Csv
    {
        public static string Q(string s)
        {
            if (s == null) s = "";
            if (s.IndexOf(',') >= 0 || s.IndexOf('"') >= 0 || s.IndexOf('\n') >= 0 || s.IndexOf('\r') >= 0)
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        public static string[] Split(string line)
        {
            List<string> parts = new List<string>();
            StringBuilder sb = new StringBuilder();
            bool q = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (q)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                        else q = false;
                    }
                    else sb.Append(c);
                }
                else
                {
                    if (c == '"') q = true;
                    else if (c == ',') { parts.Add(sb.ToString()); sb.Length = 0; }
                    else sb.Append(c);
                }
            }
            parts.Add(sb.ToString());
            return parts.ToArray();
        }
    }

    internal static class LnkReader
    {
        public static HashSet<string> KnownExt = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "doc","docx","docm","xls","xlsx","xlsm","ppt","pptx","pps","ppsx","pdf","txt","rtf","csv",
            "wps","et","dps","ofd","enbx","epub","md","xmind",
            "mp4","avi","mkv","mov","wmv","flv","rmvb","mpg","mpeg","ts","m4v",
            "mp3","wav","m4a","flac","wma","aac","ogg",
            "jpg","jpeg","png","gif","bmp","webp","svg","tif","tiff","psd","ico",
            "html","htm","mht","mhtml","swf","xml","json",
            "zip","rar","7z","iso","exe","apk","msi"
        };

        public static bool LooksAbsolute(string p)
        {
            if (p == null || p.Length < 5) return false;
            if (p.StartsWith("\\\\")) return p.Length > 6;
            return char.IsLetter(p[0]) && p[1] == ':' && (p[2] == '\\' || p[2] == '/');
        }

        private static void Flush(List<string> into, StringBuilder sb)
        {
            if (sb.Length >= 5)
            {
                string s = sb.ToString().Trim().TrimEnd('.');
                if (LooksAbsolute(s)) into.Add(s);
            }
            sb.Length = 0;
        }

        public static List<string> AllPaths(byte[] b)
        {
            List<string> all = new List<string>();
            for (int off = 0; off <= 1; off++)
            {
                StringBuilder sb = new StringBuilder();
                for (int i = off; i + 1 < b.Length; i += 2)
                {
                    char c = (char)(b[i] | (b[i + 1] << 8));
                    bool ok = (c >= 0x20 && c <= 0xD7FF) || (c >= 0xE000 && c <= 0xFFFD);
                    if (ok) sb.Append(c); else Flush(all, sb);
                }
                Flush(all, sb);
            }

            for (int i = 0; i + 3 < b.Length; i++)
            {
                bool drive = char.IsLetter((char)b[i]) && b[i + 1] == ':' && (b[i + 2] == '\\' || b[i + 2] == '/');
                bool unc = b[i] == '\\' && b[i + 1] == '\\';
                if (!drive && !unc) continue;
                int j = i;
                int end = Math.Min(b.Length, i + 520);
                while (j < end)
                {
                    byte v = b[j];
                    if (v < 0x20 || v == 0x7F) break;
                    j++;
                }
                if (j - i < 5) continue;
                byte[] slice = new byte[j - i];
                Array.Copy(b, i, slice, 0, slice.Length);
                string s = null;
                try { s = Encoding.GetEncoding(936).GetString(slice); } catch { }
                if (s == null) s = Encoding.ASCII.GetString(slice);
                s = s.Trim().TrimEnd('.');
                if (LooksAbsolute(s)) all.Add(s);
                else if (s.Length > 4) all.Add(s);
                i = j - 1;
            }

            List<string> result = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string s in all)
            {
                string k = s.Trim().TrimEnd('.').ToLowerInvariant();
                if (k.Length < 5 || !seen.Add(k)) continue;
                result.Add(s.Trim().TrimEnd('.'));
            }
            return result;
        }

        public static string Best(byte[] b, string fallback)
        {
            List<string> cands = AllPaths(b);
            string best = null;
            int bestScore = int.MinValue;
            foreach (string p in cands)
            {
                int score = p.Length;
                string ext = "";
                try { ext = Path.GetExtension(p); } catch { }
                if (ext.Length > 1 && KnownExt.Contains(ext.TrimStart('.'))) score += 300;
                if (p.IndexOf("\\Windows\\", StringComparison.OrdinalIgnoreCase) >= 0) score -= 400;
                if (p.IndexOf("\\AppData\\", StringComparison.OrdinalIgnoreCase) >= 0) score -= 100;
                if (p.StartsWith("\\\\")) score -= 50;
                if (score > bestScore) { bestScore = score; best = p; }
            }
            return best == null ? fallback : best;
        }
    }

    internal class Scanner
    {
        private Config cfg;
        private string sourceDir;
        private string logDir;
        private State state;
        private object csvLock = new object();

        public Scanner(Config cfg, string source, string log, State st)
        {
            this.cfg = cfg;
            this.sourceDir = source;
            this.logDir = log;
            this.state = st;
        }

        public State State { get { return state; } set { state = value; } }
        public string SourceDir { get { return sourceDir; } }
        public string LogDir { get { return logDir; } set { logDir = value; } }
        public string CsvPath { get { return Path.Combine(logDir, "打开记录.csv"); } }

        private HashSet<string> recentPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public List<Rec> Scan(out string error)
        {
            List<Rec> recs = new List<Rec>();
            recentPaths.Clear();
            error = null;
            try
            {
                Directory.CreateDirectory(logDir);
                if (Directory.Exists(sourceDir))
                {
                    foreach (string f in Directory.GetFiles(sourceDir, "*.lnk"))
                    {
                        try { ScanLink(f, recs); }
                        catch (Exception ex) { if (error == null) error = ex.Message; }
                    }
                }
                if (cfg.IncludeJumpLists) { try { ScanJumpLists(recs, recentPaths); } catch { } }
                state.Save();
            }
            catch (Exception ex) { error = ex.Message; }
            return recs;
        }

        private void ScanLink(string file, List<Rec> outRecs)
        {
            FileInfo fi = new FileInfo(file);
            if (!fi.Exists) return;
            long ticks = fi.LastWriteTimeUtc.Ticks;
            long old;
            if (state.LinkTicks.TryGetValue(file, out old) && old == ticks) return;

            byte[] data = null;
            try
            {
                using (FileStream fs = new FileStream(file, FileMode.Open, FileAccess.Read,
                           FileShare.ReadWrite | FileShare.Delete))
                {
                    int len = (int)fs.Length;
                    data = new byte[len];
                    int got = 0;
                    while (got < len)
                    {
                        int k = fs.Read(data, got, len - got);
                        if (k <= 0) break;
                        got += k;
                    }
                    if (got < len) data = null;
                }
            }
            catch { data = null; }
            // 读不到（文件正被资源管理器改写）就不写状态，下一轮重试
            if (data == null) return;
            string fallback = Path.GetFileNameWithoutExtension(file);
            string target = LnkReader.Best(data, fallback);

            state.LinkTicks[file] = ticks;
            state.Touch();

            Rec r = new Rec();
            r.Time = fi.LastWriteTime;
            r.Created = fi.CreationTime;
            r.Path = target;
            recentPaths.Add(target.ToLowerInvariant());
            r.Name = SafeName(target);
            r.Source = "最近使用";
            if (!Accept(r)) return;
            if (!state.RecentKeys.Add(r.Path.ToLowerInvariant() + "|" + r.Time.ToString("yyyyMMddHHmm"))) return;
            outRecs.Add(r);
            AppendCsv(r);
        }

        private void ScanJumpLists(List<Rec> outRecs, HashSet<string> recentPaths)
        {
            if (!Directory.Exists(Paths.JumpDir)) return;
            foreach (string f in Directory.GetFiles(Paths.JumpDir, "*.automaticDestinations-ms"))
            {
                try
                {
                    FileInfo fi = new FileInfo(f);
                    long ticks = fi.LastWriteTimeUtc.Ticks;
                    long old;
                    if (state.JumpTicks.TryGetValue(f, out old) && old == ticks) continue;

                    byte[] data = null;
                    try
                    {
                        using (FileStream js = new FileStream(f, FileMode.Open, FileAccess.Read,
                                   FileShare.ReadWrite | FileShare.Delete))
                        {
                            int len = (int)js.Length;
                            data = new byte[len];
                            int g = 0;
                            while (g < len)
                            {
                                int k = js.Read(data, g, len - g);
                                if (k <= 0) break;
                                g += k;
                            }
                        }
                    }
                    catch { continue; }
                    List<string> cands = LnkReader.AllPaths(data);

                    bool baselined = state.JumpBase.Contains(f);
                    state.JumpTicks[f] = ticks;
                    if (!baselined) state.JumpBase.Add(f);
                    state.Touch();
                    if (!baselined) continue;

                    // 跳转列表是「最多最近使用的 N 个」清单，文件一变就整份重写。
                    // 只把最靠前（最新）的两条当成"刚打开"，其余仅做已见标记，
                    // 否则每次变化都会把整份历史清单当成新记录倒出来。
                    int emitted = 0;
                    foreach (string p in cands)
                    {
                        string h = f + "\t" + Hashing.Fnv(p.ToLowerInvariant());
                        if (!state.JumpSeen.Add(h)) continue;
                        state.Touch();
                        if (emitted >= 2) continue;
                        string low = p.ToLowerInvariant();
                        if (recentPaths.Contains(low)) continue;   // 同一轮已由「最近使用」记过
                        Rec r = new Rec();
                        r.Time = fi.LastWriteTime;
                        r.Created = fi.LastWriteTime;
                        r.Path = p;
                        r.Name = SafeName(p);
                        r.Source = "应用记录";
                        if (!Accept(r)) continue;
                        if (!state.RecentKeys.Add(r.Path.ToLowerInvariant() + "|" + r.Time.ToString("yyyyMMddHHmm"))) continue;
                        outRecs.Add(r);
                        AppendCsv(r);
                        emitted++;
                    }
                }
                catch { }
            }
        }

        private static string SafeName(string p)
        {
            try
            {
                string n = Path.GetFileName(p);
                return string.IsNullOrEmpty(n) ? p : n;
            }
            catch { return p; }
        }

        private bool Accept(Rec r)
        {
            string p = r.Path;
            if (string.IsNullOrEmpty(p)) return false;
            string low = p.ToLowerInvariant();
            if (low.IndexOf("\\appdata\\local\\temp\\") >= 0) return false;
            if (low.IndexOf("\\windows\\recent") >= 0) return false;
            if (low.StartsWith("c:\\windows\\")) return false;
            if (low.StartsWith("c:\\program files")) return false;
            if (!cfg.OnlyDocs) return true;
            string ext = "";
            try { ext = Path.GetExtension(p); } catch { }
            if (ext.Length < 2) return false;
            return LnkReader.KnownExt.Contains(ext.TrimStart('.'));
        }

        private void AppendCsv(Rec r)
        {
            lock (csvLock)
            {
                try
                {
                    bool exists = File.Exists(CsvPath) && new FileInfo(CsvPath).Length > 0;
                    using (StreamWriter sw = new StreamWriter(CsvPath, true, new UTF8Encoding(true)))
                    {
                        if (!exists) sw.WriteLine("时间,文件名,完整路径,来源,创建时间");
                        sw.WriteLine(Csv.Q(r.Time.ToString("yyyy-MM-dd HH:mm:ss")) + "," + Csv.Q(r.Name) + "," +
                                     Csv.Q(r.Path) + "," + Csv.Q(r.Source) + "," +
                                     Csv.Q(r.Created == DateTime.MinValue ? "" : r.Created.ToString("yyyy-MM-dd HH:mm:ss")));
                        sw.Flush();
                    }
                }
                catch { }
            }
        }
    }

    // ==================== U 盘 ====================
    internal class UsbResult
    {
        public DateTime Time;
        public string Letter;
        public string Label;
        public int Files;
        public int Copied;
        public string DestDir;
        public string Error;
    }

    internal static class UsbService
    {
        private static object csvLock = new object();

        public static string SummaryPath(string logDir) { return Path.Combine(logDir, "U盘记录.csv"); }
        public static string DetailPath(string logDir) { return Path.Combine(logDir, "U盘明细.csv"); }
        public static string ArchiveDir(string logDir) { return Path.Combine(logDir, "U盘留档"); }

        public static UsbResult Process(string root, string letter, string label, bool copy, string logDir, int maxMB)
        {
            UsbResult res = new UsbResult();
            res.Time = DateTime.Now;
            res.Letter = letter;
            res.Label = label;

            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            string safeLabel = Sanitize(label);
            string dest = Path.Combine(ArchiveDir(logDir), stamp + "_" + letter.Replace(":", "") + (safeLabel.Length > 0 ? "_" + safeLabel : ""));
            res.DestDir = dest;

            List<string> files = new List<string>();
            Collect(root, files, 0, 20000);
            string lg = logDir.TrimEnd('\\').ToLowerInvariant();
            files.RemoveAll(delegate(string s) { return s.ToLowerInvariant().StartsWith(lg); });

            StringBuilder detail = new StringBuilder();
            bool detailExists = File.Exists(DetailPath(logDir)) && new FileInfo(DetailPath(logDir)).Length > 0;
            if (!detailExists) detail.AppendLine("时间,盘符,卷标,相对路径,大小KB,是否复制,留档位置");

            HashSet<string> doneCopy = LoadCopied(DetailPath(logDir));
            int copied = 0;
            foreach (string f in files)
            {
                string rel;
                try { rel = f.Substring(root.Length).TrimStart('\\'); } catch { rel = f; }
                long size = 0;
                try { size = new FileInfo(f).Length; } catch { }
                // 插盘只登记清单，不复制内容；真正要留档的是"被打开过的文件"，
                // 由 MainForm 在拿到新记录时调用 ArchiveFiles 单独归档。
                bool ok = false;
                string saved = "";
                detail.Append(Csv.Q(res.Time.ToString("yyyy-MM-dd HH:mm:ss"))).Append(',')
                      .Append(Csv.Q(letter)).Append(',').Append(Csv.Q(label)).Append(',')
                      .Append(Csv.Q(rel)).Append(',').Append((size / 1024)).Append(',')
                      .Append(ok ? "已复制" : "仅记录").Append(',').Append(Csv.Q(saved)).Append('\n');
            }

            res.Files = files.Count;
            res.Copied = copied;

            lock (csvLock)
            {
                try
                {
                    Directory.CreateDirectory(logDir);
                    bool exists = File.Exists(SummaryPath(logDir)) && new FileInfo(SummaryPath(logDir)).Length > 0;
                    using (StreamWriter sw = new StreamWriter(SummaryPath(logDir), true, new UTF8Encoding(true)))
                    {
                        if (!exists) sw.WriteLine("时间,盘符,卷标,文件数,已复制,留档目录");
                        sw.WriteLine(Csv.Q(res.Time.ToString("yyyy-MM-dd HH:mm:ss")) + "," + Csv.Q(letter) + "," +
                                     Csv.Q(label) + "," + files.Count + "," + copied + "," +
                                     Csv.Q(copied > 0 ? dest : ""));
                        sw.Flush();
                    }
                    using (StreamWriter sw2 = new StreamWriter(DetailPath(logDir), true, new UTF8Encoding(true)))
                    {
                        sw2.Write(detail.ToString());
                        sw2.Flush();
                    }
                }
                catch (Exception ex) { res.Error = ex.Message; }
            }
            return res;
        }

        public static string ArchiveRoot(string logDir) { return Path.Combine(ArchiveDir(logDir), "打开即存档"); }

        public static string IndexPath(string logDir) { return Path.Combine(ArchiveRoot(logDir), "索引.tsv"); }

        public static Dictionary<string, string> LoadIndex(string logDir)
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string f = IndexPath(logDir);
                if (!File.Exists(f)) return map;
                foreach (string line in File.ReadAllLines(f, Encoding.UTF8))
                {
                    string[] p = line.Split('\t');
                    if (p.Length < 2 || p[0].Length == 0) continue;
                    map[p[0]] = p[1];
                }
            }
            catch { }
            return map;
        }

        private static void SaveIndex(string logDir, Dictionary<string, string> map)
        {
            try
            {
                Directory.CreateDirectory(ArchiveRoot(logDir));
                StringBuilder sb = new StringBuilder();
                foreach (KeyValuePair<string, string> kv in map) sb.Append(kv.Key).Append('\t').Append(kv.Value).Append('\n');
                string f = IndexPath(logDir);
                string tmp = f + ".tmp";
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
                if (File.Exists(f)) File.Delete(f);
                File.Move(tmp, f);
            }
            catch { }
        }

        // 原始路径 → 留档副本；找不到返回 null
        public static string FindArchive(string logDir, string original)
        {
            if (string.IsNullOrEmpty(original)) return null;
            string v;
            if (!LoadIndex(logDir).TryGetValue(original, out v)) return null;
            try { if (File.Exists(v)) return v; } catch { }
            return null;
        }

        private static string ShortHash(string s)
        {
            uint h = 2166136261;
            string low = s.ToLowerInvariant();
            for (int i = 0; i < low.Length; i++) { h ^= low[i]; h *= 16777619; }
            return (h % 0x10000).ToString("x4");
        }

        private static void CopyWithRetry(string from, string to)
        {
            int tries = 0;
            while (true)
            {
                try { File.Copy(from, to, true); return; }
                catch
                {
                    if (++tries >= 3) throw;
                    System.Threading.Thread.Sleep(250);
                }
            }
        }

        // 只归档"被打开过"的文件；已归档但原件变了的就地覆盖，不产生第二份
        public static int ArchiveFiles(List<string> paths, string logDir, int maxMB)
        {
            if (paths == null || paths.Count == 0) return 0;
            string root = ArchiveRoot(logDir);
            Dictionary<string, string> idx = LoadIndex(logDir);
            int n = 0;
            foreach (string f in paths)
            {
                try
                {
                    FileInfo fi = new FileInfo(f);
                    if (!fi.Exists) continue;
                    if (fi.Length > (long)maxMB * 1024L * 1024L) continue;

                    string letter = "";
                    string label = "";
                    try
                    {
                        DriveInfo d = new DriveInfo(Path.GetPathRoot(f));
                        letter = d.Name.Substring(0, 2);
                        try { label = d.VolumeLabel; } catch { }
                    }
                    catch { }

                    string existing;
                    idx.TryGetValue(f, out existing);
                    if (existing != null && File.Exists(existing))
                    {
                        FileInfo ti = new FileInfo(existing);
                        if (ti.Length == fi.Length && ti.LastWriteTime == fi.LastWriteTime) continue;  // 已是最新
                        CopyWithRetry(f, existing);
                        File.SetLastWriteTime(existing, fi.LastWriteTime);
                        idx[f] = existing;
                        n++;
                        AppendDetail(logDir, letter, label, f, fi.Length, existing);
                        continue;
                    }

                    string sub = Path.Combine(root, DateTime.Now.ToString("yyyyMM"));
                    Directory.CreateDirectory(sub);
                    string target = Path.Combine(sub, fi.Name);
                    if (File.Exists(target))
                        target = Path.Combine(sub, Path.GetFileNameWithoutExtension(fi.Name) + "_" + ShortHash(f) + fi.Extension);
                    CopyWithRetry(f, target);
                    File.SetLastWriteTime(target, fi.LastWriteTime);
                    idx[f] = target;
                    n++;
                    AppendDetail(logDir, letter, label, f, fi.Length, target);
                }
                catch { }
            }
            if (n > 0) SaveIndex(logDir, idx);
            return n;
        }

        private static void AppendDetail(string logDir, string letter, string label, string path, long size, string target)
        {
            lock (csvLock)
            {
                try
                {
                    bool exists = File.Exists(DetailPath(logDir)) && new FileInfo(DetailPath(logDir)).Length > 0;
                    using (StreamWriter sw = new StreamWriter(DetailPath(logDir), true, new UTF8Encoding(true)))
                    {
                        if (!exists) sw.WriteLine("时间,盘符,卷标,相对路径,大小KB,是否复制,留档位置");
                        sw.Write(Csv.Q(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")) + "," + Csv.Q(letter) + "," +
                                 Csv.Q(label) + "," + Csv.Q(path) + "," + (size / 1024) + ",已复制," +
                                 Csv.Q(target) + "\n");
                        sw.Flush();
                    }
                }
                catch { }
            }
        }

        // 插回 U 盘时，把之前留过档、但盘上内容已经变了的那些刷新一遍
        public static int RefreshArchive(string root, string logDir, int maxMB)
        {
            List<string> again = new List<string>();
            try
            {
                Dictionary<string, string> idx = LoadIndex(logDir);
                foreach (KeyValuePair<string, string> kv in idx)
                {
                    if (!kv.Key.StartsWith(root, StringComparison.OrdinalIgnoreCase)) continue;
                    try
                    {
                        FileInfo fi = new FileInfo(kv.Key);
                        if (!fi.Exists) continue;
                        FileInfo ti = new FileInfo(kv.Value);
                        if (!ti.Exists) { again.Add(kv.Key); continue; }
                        if (ti.Length != fi.Length || ti.LastWriteTime != fi.LastWriteTime) again.Add(kv.Key);
                    }
                    catch { }
                }
            }
            catch { }
            return ArchiveFiles(again, logDir, maxMB);
        }

        private static HashSet<string> LoadCopied(string detailPath)
        {
            HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(detailPath)) return set;
                string[] lines = File.ReadAllLines(detailPath, Encoding.UTF8);
                for (int i = 1; i < lines.Length; i++)
                {
                    if (lines[i].Length == 0) continue;
                    string[] f = Csv.Split(lines[i]);
                    if (f.Length < 6) continue;
                    if (f[5] != "已复制") continue;
                    set.Add(f[2] + "|" + f[3] + "|" + f[4]);
                }
            }
            catch { }
            return set;
        }

        private static void Collect(string dir, List<string> into, int depth, int cap)
        {
            if (depth > 6 || into.Count >= cap) return;
            string[] subs = null;
            string[] files = null;
            try { subs = Directory.GetDirectories(dir); } catch { }
            try { files = Directory.GetFiles(dir); } catch { }
            if (files != null)
            {
                foreach (string f in files)
                {
                    if (into.Count >= cap) return;
                    string name = Path.GetFileName(f).ToLowerInvariant();
                    if (name.StartsWith("$") || name == "desktop.ini" || name == "thumbs.db") continue;
                    string ext = "";
                    try { ext = Path.GetExtension(f).TrimStart('.').ToLowerInvariant(); } catch { }
                    if (!LnkReader.KnownExt.Contains(ext)) continue;
                    try
                    {
                        FileAttributes a = File.GetAttributes(f);
                        if ((a & FileAttributes.System) == FileAttributes.System) continue;
                    }
                    catch { continue; }
                    into.Add(f);
                }
            }
            if (subs != null)
                foreach (string d in subs)
                    if (!Path.GetFileName(d).StartsWith("$") && !Path.GetFileName(d).Equals("System Volume Information", StringComparison.OrdinalIgnoreCase))
                        Collect(d, into, depth + 1, cap);
        }

        private static string Sanitize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            char[] bad = Path.GetInvalidFileNameChars();
            StringBuilder sb = new StringBuilder();
            foreach (char c in s)
            {
                bool skip = false;
                foreach (char b in bad) if (b == c) { skip = true; break; }
                if (!skip) sb.Append(c);
            }
            return sb.ToString().Trim();
        }
    }

    internal static class AutoStart
    {
        private const string RunKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";
        private const string Name = "FileOpenTracker";

        public static bool IsOn()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, false))
                {
                    if (k == null) return false;
                    return k.GetValue(Name) != null;
                }
            }
            catch { return false; }
        }

        public static void Set(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (k == null) return;
                    if (on) k.SetValue(Name, "\"" + Application.ExecutablePath + "\" --tray");
                    else k.DeleteValue(Name, false);
                }
            }
            catch { }
        }
    }
}
