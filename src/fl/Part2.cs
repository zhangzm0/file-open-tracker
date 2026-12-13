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
    internal class Agg
    {
        public string Name;
        public string Path;
        public DateTime Last;
        public DateTime Created;
        public int Count;
        public double Score;
    }

    internal class TabStrip : Control
    {
        private string[] items = new string[0];
        private int selected;

        public event EventHandler SelectedIndexChanged;

        public TabStrip()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            Height = 36;
        }

        public int SelectedIndex
        {
            get { return selected; }
            set { selected = value; Invalidate(); }
        }

        public void SetItems(string[] t) { items = t; Invalidate(); }

        private Rectangle TabRect(int i)
        {
            int x = 6;
            for (int k = 0; k < i; k++)
                x += TextRenderer.MeasureText(items[k], Theme.FontBase).Width + 34;
            int w = TextRenderer.MeasureText(items[i], Theme.FontBase).Width + 34;
            return new Rectangle(x, 0, w, 34);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (TabRect(i).Contains(e.Location))
                {
                    if (i != selected)
                    {
                        selected = i;
                        Invalidate();
                        if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                    }
                    break;
                }
            }
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Gfx.Setup(g);
            using (SolidBrush b = new SolidBrush(Theme.Bg)) g.FillRectangle(b, ClientRectangle);
            for (int i = 0; i < items.Length; i++)
            {
                Rectangle r = TabRect(i);
                bool sel = (i == selected);
                TextRenderer.DrawText(g, items[i], Theme.FontBase, r,
                    sel ? Theme.Text : Theme.TextDim,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                if (sel)
                {
                    using (SolidBrush b = new SolidBrush(Theme.Accent))
                        g.FillRectangle(b, r.X + 12, r.Bottom - 2, r.Width - 24, 2);
                }
            }
        }
    }

    internal class MainForm : Form
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private Config cfg;
        private State state;
        private Scanner scanner;
        private bool viewer;

        private List<Rec> allRecs = new List<Rec>();
        private List<UsbResult> usbRecs = new List<UsbResult>();

        private NavRail nav;
        private Panel body;
        private Panel page1;
        private Panel page3;

        private Panel searchHost;
        private TextBox txtSearch;
        private FluentButton btnSort;
        private FluentButton btnScan;
        private FluentButton btnExport;
        private FluentButton btnOpenDir;
        private Card listCard;
        private ListView list;
        private int hoverRow = -1;
        private int sortMode = 1;      // 0 时间 1 热度 2 文件名 3 路径
        private bool sortDesc = true;
        private bool dragging;
        private bool dragged;
        private Point dragFrom;
        private PreviewPane preview;
        private bool previewOn = true;
        private int previewToken;

        private Card setCard;
        private Label lblDir;
        private FluentButton btnPick;
        private FluentButton btnInterval;
        private FluentToggle tglStartup;
        private FluentToggle tglDocs;
        private FluentToggle tglQuiet;
        private FluentToggle tglCopy;
        private FluentToggle tglPreview;
        private FluentButton btnArchive;
        private List<SettingRow> rows = new List<SettingRow>();
        private StatusStrip status;
        private ToolStripStatusLabel lblCount, lblToday, lblDirBar, lblRight;

        private NotifyIcon tray;
        private System.Windows.Forms.Timer timer;
        private System.Windows.Forms.Timer usbTimer;
        private FileSystemWatcher recentWatch;
        private System.Windows.Forms.Timer debounce;
        private HashSet<string> knownDrives = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private bool scanning;
        private bool exiting;
        private int rangeIndex = 2;
        private DateTime lastScan = DateTime.MinValue;

        private class SettingRow
        {
            public Control C;
            public int Y;
        }

        public bool StartHidden;

        public static int StartSort = -1;

        public MainForm(Config cfg, State st, Scanner sc, bool viewer)
        {
            if (StartSort >= 0)
            {
                sortMode = StartSort;
                sortDesc = (sortMode == 0 || sortMode == 1);
            }
            this.cfg = cfg;
            this.state = st;
            this.scanner = sc;
            this.viewer = viewer;

            Text = viewer ? "文件打开记录 · 只读查看" : "文件打开记录";
            Width = 1080;
            Height = 700;
            MinimumSize = new Size(920, 540);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            Font = Theme.FontBase;
            try
            {
                System.Reflection.Assembly asm = System.Reflection.Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream("FileOpenTracker.app.ico"))
                {
                    if (s != null) this.Icon = new Icon(s, new Size(32, 32));
                }
            }
            catch { }
            if (this.Icon == null)
            {
                try { this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            }

            body = new Panel();
            body.Dock = DockStyle.Fill;
            body.BackColor = Theme.Bg;

            nav = new NavRail();
            nav.Dock = DockStyle.Left;
            if (viewer) nav.SetItems(new string[] { "打开记录" }, new string[] { "\uE81C" });
            else nav.SetItems(new string[] { "打开记录", "设置" }, new string[] { "\uE81C", "\uE713" });
            nav.SelectedIndexChanged += delegate { ShowPage(nav.SelectedIndex); };

            Controls.Add(body);
            Controls.Add(nav);

            page1 = MakePage();
            page3 = MakePage();
            body.Controls.Add(page1);
            body.Controls.Add(page3);

            BuildPage1();
            BuildPage3();

            page1.Resize += delegate { LayoutPage1(); };
            page3.Resize += delegate { LayoutPage3(); };
            LayoutPage1();
            LayoutPage3();
            ShowPage(0);

            BuildTray();

            LoadHistory();
            RefreshList();

            timer = new System.Windows.Forms.Timer();
            timer.Interval = Math.Max(5, cfg.Interval) * 1000;
            timer.Tick += delegate { DoScan(); };
            if (!cfg.Paused) timer.Start();

            usbTimer = new System.Windows.Forms.Timer();
            usbTimer.Interval = 4000;
            usbTimer.Tick += delegate { CheckUsb(); };
            usbTimer.Start();

            debounce = new System.Windows.Forms.Timer();
            debounce.Interval = 1200;
            debounce.Tick += delegate { debounce.Stop(); DoScan(); };
            SetupWatcher();
            Activated += delegate { DoScan(); };

            Shown += delegate
            {
                DoScan();
                if (StartHidden) Hide();
            };
        }

        private Panel MakePage()
        {
            Panel p = new Panel();
            p.Dock = DockStyle.Fill;
            p.BackColor = Theme.Bg;
            p.Visible = false;
            return p;
        }

        private void ShowPage(int i)
        {
            page1.Visible = (i == 0);
            page3.Visible = (i == 1);
            nav.SelectedIndex = i;
        }

        // ================= 页一 =================
        private void BuildPage1()
        {
            searchHost = new Panel();
            searchHost.BackColor = Theme.Bg;
            searchHost.Paint += SearchHost_Paint;
            page1.Controls.Add(searchHost);

            txtSearch = new TextBox();
            txtSearch.BorderStyle = BorderStyle.None;
            txtSearch.Font = Theme.FontBase;
            txtSearch.BackColor = Theme.Card;
            txtSearch.Location = new Point(36, 10);
            txtSearch.Width = 200;
            txtSearch.TextChanged += delegate { RefreshList(); searchHost.Invalidate(); };
            txtSearch.HandleCreated += delegate
            {
                SendMessage(txtSearch.Handle, 0x1501, (IntPtr)1, "搜索文件名或路径");
            };
            txtSearch.GotFocus += delegate { txtSearch.ForeColor = Theme.Text; };
            searchHost.Controls.Add(txtSearch);

            btnSort = new FluentButton();
            btnSort.Ghost = true;
            btnSort.BackColor = Theme.Bg;
            btnSort.Click += delegate
            {
                sortMode = (sortMode + 1) % 4;
                sortDesc = (sortMode == 0 || sortMode == 1);
                ApplySortText();
                RefreshList();
            };
            page1.Controls.Add(btnSort);
            ApplySortText();

            btnExport = new FluentButton();
            btnExport.Ghost = true;
            btnExport.BackColor = Theme.Bg;
            btnExport.Text = "导出";
            btnExport.Click += delegate { Export(); };
            page1.Controls.Add(btnExport);


            listCard = new Card();
            listCard.Padding = new Padding(12, 8, 12, 10);
            page1.Controls.Add(listCard);

            list = new ListView();
            list.View = View.Details;
            list.FullRowSelect = true;
            list.HideSelection = false;
            list.BorderStyle = BorderStyle.None;
            list.BackColor = Color.White;
            list.ForeColor = Theme.Text;
            list.Font = Theme.FontBase;
            list.Dock = DockStyle.None;
            list.OwnerDraw = true;
            list.ColumnClick += new ColumnClickEventHandler(List_ColumnClick);
            list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            list.ShowItemToolTips = true;
            list.Columns.Add("", 34);
            list.Columns.Add("文件名", 250);
            list.Columns.Add("完整路径", 400);
            list.Columns.Add("次数", 56);
            list.Columns.Add("时间", 104);
            ImageList il = new ImageList();
            il.ImageSize = new Size(1, 34);
            list.SmallImageList = il;
            list.DrawColumnHeader += List_DrawColumnHeader;
            list.DrawItem += delegate(object s, DrawListViewItemEventArgs e) { };
            list.DrawSubItem += List_DrawSubItem;
            list.MouseMove += List_MouseMove;
            list.MouseLeave += delegate { hoverRow = -1; list.Invalidate(); };
            list.Resize += delegate { ApplyColumnWidths(list.Width); };
            list.DoubleClick += delegate { OpenSelected(); };

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = Theme.FontBase;
            menu.Items.Add("打开", null, delegate { OpenSelected(); });
            menu.Items.Add("打开所在文件夹", null, delegate { RevealSelected(); });
            menu.Items.Add("复制完整路径", null, delegate
            {
                if (list.SelectedItems.Count == 0) return;
                Agg a = list.SelectedItems[0].Tag as Agg;
                if (a != null) { try { Clipboard.SetText(a.Path); } catch { } }
            });
            list.ContextMenuStrip = menu;
            list.SelectedIndexChanged += delegate { UpdatePreview(); };
            listCard.Controls.Add(list);

            preview = new PreviewPane();
            preview.Visible = false;
            listCard.Controls.Add(preview);

            status = new StatusStrip();
            status.BackColor = Theme.Bg;
            status.SizingGrip = false;
            lblCount = new ToolStripStatusLabel("0 项");
            lblToday = new ToolStripStatusLabel("今日 0");
            lblDirBar = new ToolStripStatusLabel("");
            lblRight = new ToolStripStatusLabel("就绪");
            lblRight.Spring = true;
            lblRight.TextAlign = ContentAlignment.MiddleRight;
            status.Items.Add(lblCount);
            status.Items.Add(new ToolStripSeparator());
            status.Items.Add(lblToday);
            status.Items.Add(new ToolStripSeparator());
            status.Items.Add(lblDirBar);
            status.Items.Add(lblRight);
            page1.Controls.Add(status);
            status.BringToFront();


        }

        private void LayoutPage1()
        {
            int w = page1.ClientSize.Width;
            int h = page1.ClientSize.Height;
            if (w < 240) return;
            searchHost.SetBounds(20, 16, 320, 34);
            txtSearch.Width = 256;
            btnSort.SetBounds(348, 16, 88, 34);
            btnExport.SetBounds(w - 20 - 76, 16, 76, 34);
            listCard.SetBounds(16, 62, w - 32, Math.Max(120, h - 62 - 30));

            int cw = listCard.Width;
            int ch = listCard.Height;
            int paneW = 280;
            int listW = previewOn ? cw - paneW - 24 : cw - 24;
            list.SetBounds(12, 8, Math.Max(160, listW), ch - 18);
            preview.Visible = previewOn;
            if (previewOn) preview.SetBounds(cw - paneW - 12, 8, paneW, ch - 18);
            if (list.Width > 360) ApplyColumnWidths(list.Width);
        }

        private void ApplyColumnWidths(int lw)
        {
            if (list.Columns.Count < 4) return;
            int avail = Math.Max(200, lw - 24);
            int c0 = 34, c3 = 56, c4 = 104;
            int c1 = Math.Max(130, (int)(avail * 0.32));
            int c2 = avail - c0 - c1 - c3 - c4;
            if (c2 < 110)
            {
                c1 = Math.Max(110, avail - c0 - c3 - c4 - 110);
                c2 = avail - c0 - c1 - c3 - c4;
            }
            list.Columns[0].Width = c0;
            list.Columns[1].Width = c1;
            list.Columns[2].Width = Math.Max(80, c2);
            list.Columns[3].Width = c3;
            list.Columns[4].Width = c4;
        }

        private void SearchHost_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Gfx.Setup(g);
            Rectangle r = new Rectangle(0, 0, searchHost.Width - 1, searchHost.Height - 1);
            using (GraphicsPath p = Gfx.Round(r, 6))
            {
                using (SolidBrush b = new SolidBrush(Theme.Card)) g.FillPath(b, p);
                using (Pen pen = new Pen(Theme.Border)) g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, "\uE721", Theme.FontGlyph, new Rectangle(10, 0, 22, searchHost.Height),
                Theme.TextDim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }

        private void List_DrawColumnHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(Theme.HeaderBg)) e.Graphics.FillRectangle(b, e.Bounds);
            using (Pen pen = new Pen(Color.FromArgb(229, 229, 229))) e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            Rectangle r = e.Bounds;
            r.X += 10;
            int colMode = (e.ColumnIndex == 1) ? 2 : (e.ColumnIndex == 2) ? 3 : (e.ColumnIndex == 3) ? 1 : (e.ColumnIndex == 4) ? 0 : -1;
            if (colMode == sortMode)
            {
                TextRenderer.DrawText(e.Graphics, sortDesc ? "\u25BC" : "\u25B2", Theme.FontSmall,
                    new Rectangle(e.Bounds.Right - 16, e.Bounds.Y, 12, e.Bounds.Height),
                    Theme.Accent, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                r.Width -= 14;
            }
            TextRenderer.DrawText(e.Graphics, e.Header.Text, Theme.FontBase, r, Color.FromArgb(70, 70, 70),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }

        private void List_DrawSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            Color bg = e.Item.Selected ? Theme.ListSel : (e.ItemIndex == hoverRow ? Color.FromArgb(240, 246, 252) : Color.White);
            using (SolidBrush b = new SolidBrush(bg)) e.Graphics.FillRectangle(b, e.Bounds);
            if (e.ColumnIndex == 0)
            {
                Agg rec = e.Item.Tag as Agg;
                string ext = "";
                if (rec != null) { try { ext = Path.GetExtension(rec.Path); } catch { } }
                Bitmap ico = FileIcons.Get(ext);
                if (ico != null)
                    e.Graphics.DrawImage(ico, e.Bounds.X + 9, e.Bounds.Y + (e.Bounds.Height - 16) / 2, 16, 16);
                return;
            }
            Rectangle r = e.Bounds;
            r.X += 10;
            r.Width -= 14;
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, Theme.FontBase, r, Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private void List_MouseMove(object sender, MouseEventArgs e)
        {
            ListViewItem it = list.GetItemAt(10, e.Y);
            int idx = it == null ? -1 : it.Index;
            if (idx != hoverRow) { hoverRow = idx; list.Invalidate(); }
        }

        // ================= 页三 =================
        private void BuildPage3()
        {
            setCard = new Card();
            page3.Controls.Add(setCard);
            HookScroll(page3);
            HookScroll(setCard);
            setCard.MouseClick += delegate(object s, MouseEventArgs e) { RowTap(e.Y); };

            lblDir = new Label();
            lblDir.AutoSize = false;
            lblDir.Font = Theme.FontSmall;
            lblDir.ForeColor = Theme.TextDim;
            lblDir.BackColor = Theme.Card;
            setCard.Controls.Add(lblDir);

            AddRowButton(setCard, 20, "记录目录", "", out btnPick, 96);
            btnPick.Text = "选择…";
            btnPick.Click += delegate { PickDir(); };

            AddRowButton(setCard, 92, "扫描间隔", "每隔多久检查一次新的打开记录", out btnInterval, 96);
            btnInterval.Text = cfg.Interval + " 秒";
            btnInterval.Click += delegate
            {
                cfg.Interval = cfg.Interval >= 60 ? 10 : cfg.Interval + 10;
                cfg.Save();
                btnInterval.Text = cfg.Interval + " 秒";
                timer.Interval = Math.Max(5, cfg.Interval) * 1000;
            };

            AddRowToggle(setCard, 164, "开机自动启动", "登录后静默驻留托盘开始记录", out tglStartup);
            tglStartup.Checked = AutoStart.IsOn();
            tglStartup.CheckedChanged += delegate { AutoStart.Set(tglStartup.Checked); };

            AddRowToggle(setCard, 236, "仅记录文档 / 媒体类文件", "关闭后连程序、脚本等所有打开行为一起记", out tglDocs);
            tglDocs.Checked = cfg.OnlyDocs;
            tglDocs.CheckedChanged += delegate { cfg.OnlyDocs = tglDocs.Checked; cfg.Save(); DoScan(); };

            AddRowToggle(setCard, 308, "静默模式", "插盘、复制都不弹提示；托盘图标与日志照常留痕", out tglQuiet);
            tglQuiet.Checked = cfg.Quiet;
            tglQuiet.CheckedChanged += delegate { cfg.Quiet = tglQuiet.Checked; cfg.Save(); };

            AddRowToggle(setCard, 380, "归档 U 盘里被打开的文件", "只在老师打开 U 盘文件时留副本，不整盘复制", out tglCopy);
            tglCopy.Checked = cfg.AutoCopyUsb;
            tglCopy.CheckedChanged += delegate
            {
                if (tglCopy.Checked && !cfg.AutoCopyUsb)
                {
                    DialogResult dr = MessageBox.Show(this,
                        "开启后，只有「老师在这台电脑上真正打开过的、位于 U 盘的文件」会被复制一份到留档目录，\n" +
                        "U 盘里的其它文件只登记文件名和大小，不复制内容。\n\n" +
                        "建议先告知老师本机在做文件留档。确定开启吗？",
                        "开启 U 盘打开文件归档", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
                    if (dr != DialogResult.OK) { tglCopy.Checked = false; return; }
                }
                cfg.AutoCopyUsb = tglCopy.Checked;
                cfg.Save();
            };

            AddRowButton(setCard, 452, "U 盘留档目录", "自动复制开关打开时，副本按时间分目录存放", out btnArchive, 112);
            btnArchive.Text = "打开目录";
            btnArchive.Click += delegate { OpenDir(UsbService.ArchiveDir(cfg.LogDir)); };

            AddRowButton(setCard, 524, "立即扫描一次", "不用等定时器，马上检查有没有新的打开记录", out btnScan, 96);
            btnScan.Text = "刷新";
            btnScan.Click += delegate { DoScan(); };

            AddRowToggle(setCard, 596, "显示预览栏", "在列表右侧显示缩略图和内容摘要", out tglPreview);
            tglPreview.Checked = previewOn;
            tglPreview.CheckedChanged += delegate { previewOn = tglPreview.Checked; LayoutPage1(); };

            AddRowButton(setCard, 668, "打开记录目录", "在资源管理器里打开日志所在文件夹", out btnOpenDir, 112);
            btnOpenDir.Text = "打开目录";
            btnOpenDir.Click += delegate { OpenDir(cfg.LogDir); };
        }

        // 触摸屏上整行都能点：点文字也能切开关
        private void RowTap(int y)
        {
            if (dragged) { dragged = false; return; }
            foreach (SettingRow row in rows)
            {
                if (Math.Abs(row.Y - y) > 32) continue;
                FluentToggle t = row.C as FluentToggle;
                if (t != null) { t.PerformClick(); return; }
                FluentButton b = row.C as FluentButton;
                if (b != null) { b.PerformClick(); return; }
            }
        }

        // 触摸屏没有滚轮，按住背景上下拖也能滚
        private void HookScroll(Control c)
        {
            c.MouseDown += delegate(object s, MouseEventArgs e) { dragging = true; dragged = false; dragFrom = e.Location; };
            c.MouseMove += delegate(object s, MouseEventArgs e)
            {
                if (!dragging) return;
                int dy = e.Location.Y - dragFrom.Y;
                if (!dragged && Math.Abs(dy) < 6) return;
                dragged = true;
                Point p = page3.AutoScrollPosition;
                page3.AutoScrollPosition = new Point(-p.X, -p.Y - dy);
                dragFrom = e.Location;
            };
            c.MouseUp += delegate { dragging = false; };
        }

        private void AddRowToggle(Card card, int y, string title, string desc, out FluentToggle toggle)
        {
            AddRowLabels(card, y, title, desc);
            toggle = new FluentToggle();
            toggle.SetBounds(card.Width - 80, y, 56, 30);
            toggle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            card.Controls.Add(toggle);
            SettingRow row = new SettingRow();
            row.C = toggle;
            row.Y = y;
            rows.Add(row);
        }

        private void AddRowButton(Card card, int y, string title, string desc, out FluentButton button, int w)
        {
            AddRowLabels(card, y, title, desc);
            button = new FluentButton();
            button.SetBounds(card.Width - w - 24, y - 4, w, 40);
            button.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            card.Controls.Add(button);
            SettingRow row = new SettingRow();
            row.C = button;
            row.Y = y;
            rows.Add(row);
        }

        private void AddRowLabels(Card card, int y, string title, string desc)
        {
            Label t = new Label();
            t.Text = title; t.Font = Theme.FontBase; t.ForeColor = Theme.Text;
            t.AutoSize = true; t.BackColor = Theme.Card; t.Location = new Point(24, y);
            t.Cursor = Cursors.Hand;
            t.MouseClick += delegate(object s, MouseEventArgs e) { RowTap(y); };
            card.Controls.Add(t);

            Label d = new Label();
            d.Text = desc; d.Font = Theme.FontSmall; d.ForeColor = Theme.TextDim;
            d.AutoSize = true; d.BackColor = Theme.Card; d.Location = new Point(24, y + 22);
            d.Cursor = Cursors.Hand;
            d.MouseClick += delegate(object s, MouseEventArgs e) { RowTap(y); };
            card.Controls.Add(d);
        }

        private void LayoutPage3()
        {
            int w = page3.ClientSize.Width;
            int h = page3.ClientSize.Height;
            if (w < 240) return;
            page3.AutoScroll = true;
            int need = 762;
            setCard.SetBounds(16, 16, w - 32 - SystemInformation.VerticalScrollBarWidth, Math.Max(need, h - 32));
            lblDir.SetBounds(24, 42, setCard.Width - 180, 18);
            lblDir.Text = cfg.LogDir;
            foreach (SettingRow row in rows)
                row.C.Left = setCard.Width - row.C.Width - 24;
        }

        // ================= 数据 =================
        private void LoadHistory()
        {
            try
            {
                string csv = scanner.CsvPath;
                if (!File.Exists(csv)) return;
                string[] lines = File.ReadAllLines(csv, Encoding.UTF8);
                for (int i = 1; i < lines.Length; i++)
                {
                    if (lines[i].Length == 0) continue;
                    string[] f = Csv.Split(lines[i]);
                    if (f.Length < 4) continue;
                    Rec r = new Rec();
                    DateTime t;
                    if (DateTime.TryParse(f[0], out t)) r.Time = t;
                    r.Name = f[1];
                    r.Path = f[2];
                    r.Source = f[3];
                    if (f.Length > 4 && f[4].Length > 0)
                    {
                        DateTime c;
                        if (DateTime.TryParse(f[4], out c)) r.Created = c;
                    }
                    allRecs.Add(r);
                }
                allRecs.Sort(delegate(Rec a, Rec b) { return b.Time.CompareTo(a.Time); });
            }
            catch { }
        }

        private void LoadUsbHistory()
        {
            try
            {
                string csv = UsbService.SummaryPath(cfg.LogDir);
                if (!File.Exists(csv)) return;
                string[] lines = File.ReadAllLines(csv, Encoding.UTF8);
                for (int i = lines.Length - 1; i >= 1; i--)
                {
                    if (lines[i].Length == 0) continue;
                    string[] f = Csv.Split(lines[i]);
                    if (f.Length < 6) continue;
                    UsbResult u = new UsbResult();
                    DateTime t;
                    if (DateTime.TryParse(f[0], out t)) u.Time = t;
                    u.Letter = f[1];
                    u.Label = f[2];
                    int n;
                    if (int.TryParse(f[3], out n)) u.Files = n;
                    if (int.TryParse(f[4], out n)) u.Copied = n;
                    u.DestDir = f[5];
                    usbRecs.Add(u);
                }
            }
            catch { }
        }

        private bool MatchDate(DateTime t)
        {
            DateTime today = DateTime.Today;
            if (rangeIndex == 0 && t.Date != today) return false;
            if (rangeIndex == 1 && t < today.AddDays(-6)) return false;
            return true;
        }

        private void ApplySortText()
        {
            if (btnSort == null) return;
            btnSort.Text = sortMode == 0 ? "按时间" : sortMode == 1 ? "按热度" : sortMode == 2 ? "按名称" : "按路径";
        }

        private void List_ColumnClick(object sender, ColumnClickEventArgs e)
        {
            int m = (e.Column == 1) ? 2 : (e.Column == 2) ? 3 : (e.Column == 3) ? 1 : (e.Column == 4) ? 0 : sortMode;
            if (m == sortMode && e.Column != 0) sortDesc = !sortDesc;
            else
            {
                sortMode = m;
                sortDesc = (m == 0 || m == 1);
            }
            ApplySortText();
            RefreshList();
        }

        private void RefreshList()
        {
            list.BeginUpdate();
            try
            {
                list.Items.Clear();
                string q = txtSearch.Text.Trim().ToLowerInvariant();
                DateTime now = DateTime.Now;
                Dictionary<string, Agg> map = new Dictionary<string, Agg>(StringComparer.OrdinalIgnoreCase);
                foreach (Rec r in allRecs)
                {
                    if (q.Length > 0 && (r.Name + " " + r.Path).ToLowerInvariant().IndexOf(q) < 0) continue;
                    Agg a;
                    if (!map.TryGetValue(r.Path, out a))
                    {
                        a = new Agg();
                        a.Name = r.Name;
                        a.Path = r.Path;
                        a.Last = r.Time;
                        map[r.Path] = a;
                    }
                    a.Count++;
                    if (r.Time > a.Last) a.Last = r.Time;
                    if (r.Created != DateTime.MinValue && (a.Created == DateTime.MinValue || r.Created < a.Created)) a.Created = r.Created;
                    // 热度：每开一次记 1 分，每过 7 天折半，越近的打开权重越高
                    double days = (now - r.Time).TotalDays;
                    if (days < 0) days = 0;
                    a.Score += Math.Pow(0.5, days / 7.0);
                }

                List<Agg> view = new List<Agg>(map.Values);
                view.Sort(delegate(Agg a, Agg b)
                {
                    int c;
                    if (sortMode == 1)
                    {
                        c = a.Score.CompareTo(b.Score);
                        if (c == 0) c = a.Last.CompareTo(b.Last);
                    }
                    else if (sortMode == 2) c = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                    else if (sortMode == 3) c = string.Compare(a.Path, b.Path, StringComparison.OrdinalIgnoreCase);
                    else c = a.Last.CompareTo(b.Last);
                    if (c == 0) c = a.Last.CompareTo(b.Last);
                    return sortDesc ? -c : c;
                });

                int shown = 0;
                foreach (Agg a in view)
                {
                    if (shown >= 1000) break;
                    ListViewItem it = new ListViewItem(new string[] { "", a.Name, a.Path, a.Count.ToString(), a.Last.ToString("MM-dd HH:mm") });
                    it.Tag = a;
                    it.ToolTipText = a.Path;
                    list.Items.Add(it);
                    shown++;
                }
            }
            finally { list.EndUpdate(); }
            if (previewOn && list.Items.Count > 0 && list.SelectedItems.Count == 0)
                list.Items[0].Selected = true;
            UpdateStatus();
        }

        private void UpdatePreview()
        {
            if (!previewOn) return;
            if (list.SelectedItems.Count == 0)
            {
                preview.Clear("选中一条记录查看预览");
                return;
            }
            Agg r = list.SelectedItems[0].Tag as Agg;
            if (r == null)
            {
                preview.Clear("选中一条记录查看预览");
                return;
            }
            int token = ++previewToken;
            string path = r.Path;
            DateTime created = r.Created;
            bool fromArchive = false;
            if (!File.Exists(path))
            {
                string arc = UsbService.FindArchive(cfg.LogDir, path);
                if (arc != null) { path = arc; fromArchive = true; }
            }
            preview.Clear("正在读取预览…");
            ThreadPool.QueueUserWorkItem(delegate
            {
                PreviewData d = PreviewBuilder.Build(path);
                if (created != DateTime.MinValue)
                {
                    string[] m = new string[d.Meta.Length + 1];
                    m[0] = "首次打开 " + created.ToString("yyyy-MM-dd HH:mm");
                    Array.Copy(d.Meta, 0, m, 1, d.Meta.Length);
                    d.Meta = m;
                }
                if (fromArchive)
                {
                    string[] m2 = new string[d.Meta.Length + 1];
                    m2[0] = "源文件不在，显示的是 U 盘留档";
                    Array.Copy(d.Meta, 0, m2, 1, d.Meta.Length);
                    d.Meta = m2;
                }
                try
                {
                    BeginInvoke(new MethodInvoker(delegate
                    {
                        if (token == previewToken) preview.SetData(d);
                        else if (d.Image != null) { try { d.Image.Dispose(); } catch { } }
                    }));
                }
                catch { }
            });
        }

        private void UpdateStatus()
        {
            int today = 0;
            foreach (Rec r in allRecs) if (r.Time.Date == DateTime.Today) today++;
            lblCount.Text = list.Items.Count + " 项";
            lblToday.Text = "今日 " + today + " 条";
            lblDirBar.Text = cfg.LogDir;
            string s = lastScan == DateTime.MinValue ? "就绪" : "最近扫描 " + lastScan.ToString("HH:mm:ss");
            s += cfg.Paused ? " · 已暂停" : " · 记录中";
            if (cfg.Quiet) s += " · 静默";
            lblRight.Text = s;
        }

        private void Export()
        {
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = "CSV 表格 (*.csv)|*.csv";
                d.FileName = "打开记录_" + DateTime.Now.ToString("yyyyMMdd") + ".csv";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("时间,文件名,完整路径,创建时间");
                foreach (Rec r in allRecs)
                {
                    sb.AppendLine(Csv.Q(r.Time.ToString("yyyy-MM-dd HH:mm:ss")) + "," + Csv.Q(r.Name) + "," +
                                  Csv.Q(r.Path) + "," +
                                  Csv.Q(r.Created == DateTime.MinValue ? "" : r.Created.ToString("yyyy-MM-dd HH:mm:ss")));
                }
                File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true));
                MessageBox.Show(this, "已导出：" + d.FileName, "导出完成");
            }
        }

        private void OpenSelected()
        {
            if (list.SelectedItems.Count == 0) return;
            Agg a = list.SelectedItems[0].Tag as Agg;
            if (a == null || string.IsNullOrEmpty(a.Path)) return;

            // U 盘还插着就从 U 盘打开；没插就从留档副本打开
            string target = a.Path;
            if (!File.Exists(target))
            {
                string arc = UsbService.FindArchive(cfg.LogDir, a.Path);
                if (arc != null) target = arc;
            }
            try
            {
                if (File.Exists(target))
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(target) { UseShellExecute = true });
                    if (string.Equals(target, a.Path, StringComparison.OrdinalIgnoreCase)) ArchiveOne(a.Path);
                    return;
                }
                if (Directory.Exists(a.Path))
                {
                    System.Diagnostics.Process.Start("explorer.exe", "\"" + a.Path + "\"");
                    return;
                }
            }
            catch { }
            RevealSelected();   // 实在找不到，退一步打开它原来所在的文件夹
        }

        // 从 U 盘打开时顺手校验一次留档：原件变了就更新，没变就不动
        private void ArchiveOne(string path)
        {
            if (viewer || !cfg.AutoCopyUsb) return;
            try
            {
                string root = Path.GetPathRoot(path);
                if (root == null || root.Length < 3) return;
                DriveInfo d = new DriveInfo(root);
                if (d.DriveType != DriveType.Removable) return;
            }
            catch { return; }
            string logDir = cfg.LogDir;
            int maxMB = cfg.UsbMaxMB;
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<string> one = new List<string>();
                one.Add(path);
                UsbService.ArchiveFiles(one, logDir, maxMB);
            });
        }

        private void RevealSelected()
        {
            if (list.SelectedItems.Count == 0) return;
            Agg r = list.SelectedItems[0].Tag as Agg;
            if (r == null) return;
            try
            {
                if (File.Exists(r.Path)) System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + r.Path + "\"");
                else OpenDir(cfg.LogDir);
            }
            catch { }
        }

        private void OpenDir(string dir)
        {
            try
            {
                Directory.CreateDirectory(dir);
                System.Diagnostics.Process.Start("explorer.exe", "\"" + dir + "\"");
            }
            catch { }
        }

        private void PickDir()
        {
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                d.Description = "选择记录保存目录（建议放在不会被还原的分区，如 D 盘）";
                if (Directory.Exists(cfg.LogDir)) d.SelectedPath = cfg.LogDir;
                if (d.ShowDialog(this) != DialogResult.OK) return;
                cfg.LogDir = d.SelectedPath;
                cfg.Save();
                Directory.CreateDirectory(cfg.LogDir);
                scanner.LogDir = cfg.LogDir;
                scanner.State = State.Load(Path.Combine(cfg.LogDir, ".state.tsv"));
                state = scanner.State;
                allRecs.Clear();
                usbRecs.Clear();
                LoadHistory();
                LoadUsbHistory();
                RefreshList();
                LayoutPage3();
                DoScan();
            }
        }

        // 只归档"在 U 盘上被打开过"的文件，不碰 U 盘里的其它内容
        private void ArchiveOpened(List<Rec> recs)
        {
            if (viewer || !cfg.AutoCopyUsb || recs == null || recs.Count == 0) return;
            List<string> paths = new List<string>();
            foreach (Rec r in recs)
            {
                try
                {
                    if (r.Path == null || r.Path.Length < 3) continue;
                    string root = Path.GetPathRoot(r.Path);
                    if (root == null || root.Length < 3) continue;
                    DriveInfo d = new DriveInfo(root);
                    if (d.DriveType != DriveType.Removable) continue;
                    if (!File.Exists(r.Path)) continue;
                    paths.Add(r.Path);
                }
                catch { }
            }
            if (paths.Count == 0) return;
            string logDir = cfg.LogDir;
            int maxMB = cfg.UsbMaxMB;
            ThreadPool.QueueUserWorkItem(delegate { UsbService.ArchiveFiles(paths, logDir, maxMB); });
        }

        private void DoScan()
        {
            if (scanning) return;
            scanning = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                string err;
                List<Rec> recs = scanner.Scan(out err);
                try
                {
                    BeginInvoke(new MethodInvoker(delegate
                    {
                        scanning = false;
                        lastScan = DateTime.Now;
                        if (recs.Count > 0)
                        {
                            allRecs.AddRange(recs);
                            allRecs.Sort(delegate(Rec a, Rec b) { return b.Time.CompareTo(a.Time); });
                            RefreshList();
                            ArchiveOpened(recs);
                        }
                        UpdateStatus();
                    }));
                }
                catch { scanning = false; }
            });
        }

        private void SetupWatcher()
        {
            try
            {
                string dir = scanner.SourceDir;
                if (dir == null || !Directory.Exists(dir)) return;
                recentWatch = new FileSystemWatcher(dir);
                recentWatch.IncludeSubdirectories = true;
                recentWatch.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite |
                                           NotifyFilters.Size | NotifyFilters.CreationTime;
                recentWatch.InternalBufferSize = 64 * 1024;
                recentWatch.Created += OnRecentFileEvent;
                recentWatch.Changed += OnRecentFileEvent;
                recentWatch.Renamed += delegate(object s, RenamedEventArgs e) { OnRecentFileEvent(s, null); };
                recentWatch.Error += delegate
                {
                    try
                    {
                        recentWatch.EnableRaisingEvents = false;
                        recentWatch.EnableRaisingEvents = true;
                    }
                    catch { }
                };
                recentWatch.EnableRaisingEvents = true;
            }
            catch { }
        }

        private void OnRecentFileEvent(object sender, FileSystemEventArgs e)
        {
            try
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke(new MethodInvoker(delegate
                {
                    if (debounce == null) return;
                    debounce.Stop();
                    debounce.Start();
                }));
            }
            catch { }
        }

        private void CheckUsb()
        {
            try
            {
                foreach (DriveInfo d in DriveInfo.GetDrives())
                {
                    if (d.DriveType != DriveType.Removable) continue;
                    string key = d.Name.ToUpperInvariant();
                    if (knownDrives.Contains(key)) continue;
                    knownDrives.Add(key);
                    HandleDrive(d);
                }
            }
            catch { }
        }

        private void HandleDrive(DriveInfo d)
        {
            string letter = d.Name.Substring(0, 2);
            string label = "";
            try { label = d.VolumeLabel; } catch { }
            bool copy = false;   // 插盘只登记清单，不再整盘复制
            string root = d.Name;
            string logDir = cfg.LogDir;
            int maxMB = cfg.UsbMaxMB;

            ThreadPool.QueueUserWorkItem(delegate
            {
                UsbResult res = UsbService.Process(root, letter, label, copy, logDir, maxMB);
                if (cfg.AutoCopyUsb) UsbService.RefreshArchive(root, logDir, maxMB);
                try
                {
                    BeginInvoke(new MethodInvoker(delegate
                    {
                        usbRecs.Insert(0, res);
                        string msg = "U 盘 " + letter + (label.Length > 0 ? "（" + label + "）" : "") + "\n已记录 " + res.Files + " 个文件";
                        if (res.Copied > 0) msg += "，复制 " + res.Copied + " 个";
                        if (!cfg.Quiet)
                        {
                            try { tray.ShowBalloonTip(3000, "文件打开记录", msg, ToolTipIcon.Info); } catch { }
                        }
                    }));
                }
                catch { }
            });
        }

        // ================= 托盘 / 生命周期 =================
        private void BuildTray()
        {
            tray = new NotifyIcon();
            tray.Icon = this.Icon != null ? this.Icon : SystemIcons.Application;
            tray.Text = "文件打开记录";
            tray.Visible = true;
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("显示主界面", null, delegate { ShowIt(); });
            menu.Items.Add("立即扫描", null, delegate { DoScan(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("U 盘接入记录", null, delegate { OpenDir(UsbService.ArchiveDir(cfg.LogDir)); });
            menu.Items.Add("打开记录目录", null, delegate { OpenDir(cfg.LogDir); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出", null, delegate { ExitApp(); });
            tray.ContextMenuStrip = menu;
            tray.MouseClick += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) ShowIt();
            };
        }

        private void ShowIt()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Program.ShowMessage)
            {
                ShowIt();
                return;
            }
            base.WndProc(ref m);
        }

        private void ExitApp()
        {
            exiting = true;
            try { state.Save(); } catch { }
            if (timer != null) timer.Stop();
            if (usbTimer != null) usbTimer.Stop();
            if (debounce != null) debounce.Stop();
            if (recentWatch != null)
            {
                try { recentWatch.EnableRaisingEvents = false; recentWatch.Dispose(); } catch { }
            }
            if (tray != null) tray.Visible = false;
            Close();
            Application.Exit();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!exiting)
            {
                e.Cancel = true;
                Hide();
                if (!cfg.Quiet)
                {
                    try { tray.ShowBalloonTip(1500, "文件打开记录", "仍在后台记录，单击托盘图标可打开。", ToolTipIcon.Info); }
                    catch { }
                }
                return;
            }
            base.OnFormClosing(e);
        }

        public void Screenshot(string path, int page)
        {
            Show();
            Application.DoEvents();
            ShowPage(page == 1 ? 1 : 0);
            Application.DoEvents();
            Thread.Sleep(200);
            Application.DoEvents();
            using (Bitmap bmp = new Bitmap(Width, Height))
            {
                DrawToBitmap(bmp, new Rectangle(0, 0, Width, Height));
                bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }
        }
    }

    internal static class Program
    {
        public const int ShowMessage = 0x8000 + 0x21;

        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int pid);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private static readonly IntPtr HWND_BROADCAST = new IntPtr(0xffff);

        [STAThread]
        private static int Main(string[] args)
        {
            Options opts = Options.Parse(args);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            Config cfg = Config.Load();
            if (opts.LogDir != null) cfg.LogDir = opts.LogDir;
            if (opts.Install)
            {
                AutoStart.Set(true);
                cfg.Quiet = true;
                cfg.Save();
                opts.Tray = true;
            }
            string source = opts.SourceDir != null ? opts.SourceDir : Paths.RecentDir;
            try { Directory.CreateDirectory(cfg.LogDir); } catch { }

            if (opts.Thumb != null)
            {
                try { AttachConsole(-1); } catch { }
                PreviewData pd = PreviewBuilder.Build(opts.Thumb);
                Console.WriteLine("title=" + pd.Title + " image=" + (pd.Image != null) + " body=" + pd.Body.Length);
                if (pd.Image != null && opts.ResultPath != null) pd.Image.Save(opts.ResultPath, System.Drawing.Imaging.ImageFormat.Png);
                return 0;
            }

            if (opts.ArchiveSim != null)
            {
                try { AttachConsole(-1); } catch { }
                List<string> one = new List<string>();
                one.Add(opts.ArchiveSim);
                int n = UsbService.ArchiveFiles(one, cfg.LogDir, cfg.UsbMaxMB);
                Console.WriteLine("归档 " + n + " 个；索引 " + (UsbService.FindArchive(cfg.LogDir, opts.ArchiveSim) ?? "无"));
                return 0;
            }

            if (opts.UsbSim != null)
            {
                try { AttachConsole(-1); } catch { }
                UsbResult r = UsbService.Process(opts.UsbSim.TrimEnd('\\') + "\\", "SIM", "测试U盘", false, cfg.LogDir, cfg.UsbMaxMB);
                string line = "文件 " + r.Files + " 个，复制 " + r.Copied + " 个，留档 " + r.DestDir;
                Console.WriteLine(line);
                if (opts.ResultPath != null) File.WriteAllText(opts.ResultPath, line, new UTF8Encoding(true));
                return 0;
            }

            State state = State.Load(Path.Combine(cfg.LogDir, ".state.tsv"));
            Scanner scanner = new Scanner(cfg, source, cfg.LogDir, state);

            if (opts.Once)
            {
                try { AttachConsole(-1); } catch { }
                string err;
                List<Rec> recs = scanner.Scan(out err);
                StringBuilder sb = new StringBuilder();
                sb.Append("新增 ").Append(recs.Count).Append(" 条；记录文件 ").Append(scanner.CsvPath).Append("；数据源 ").Append(source);
                if (err != null) sb.Append("；错误：").Append(err);
                Console.WriteLine(sb.ToString());
                foreach (Rec r in recs)
                    Console.WriteLine("  " + r.Time.ToString("yyyy-MM-dd HH:mm:ss") + "  " + r.Name + "  " + r.Path);
                if (opts.ResultPath != null) File.WriteAllText(opts.ResultPath, sb.ToString(), new UTF8Encoding(true));
                return err == null ? 0 : 1;
            }

            bool createdNew;
            using (Mutex m = new Mutex(true, "FileOpenTracker_SingleInstance_v1", out createdNew))
            {
                if (!createdNew)
                {
                    PostMessage(HWND_BROADCAST, ShowMessage, IntPtr.Zero, IntPtr.Zero);
                    return 0;
                }
                MainForm.StartSort = opts.Sort;
                MainForm form = new MainForm(cfg, state, scanner, opts.Viewer);
                form.StartHidden = opts.Tray;
                if (opts.ShotPath != null)
                {
                    form.Screenshot(opts.ShotPath, opts.Page);
                    return 0;
                }
                Application.Run(form);
            }
            return 0;
        }
    }
}
