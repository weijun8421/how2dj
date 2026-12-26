using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("HOW 2 DJ")]
[assembly: System.Reflection.AssemblyProduct("HOW 2 DJ")]
[assembly: System.Reflection.AssemblyDescription("Serato / Rekordbox companion widget")]
[assembly: System.Reflection.AssemblyVersion("2.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("2.0.0.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("2.0")]

namespace SeratoBuddy
{
    class SmoothPanel : Panel
    {
        public SmoothPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }
    }

    class BuddyForm : Form
    {
        public static Color Bg = Color.FromArgb(27, 29, 35);
        public static Color CardBg = Color.FromArgb(39, 42, 50);
        public static Color CardHover = Color.FromArgb(53, 57, 67);
        public static Color TextMain = Color.FromArgb(248, 249, 252);
        public static Color TextSub = Color.FromArgb(190, 193, 203);
        public static Color Accent = Color.FromArgb(255, 122, 72);
        public static Color OnAccent = Color.White;
        public static Color HeroFrom = Color.FromArgb(255, 122, 72);
        public static Color HeroTo = Color.FromArgb(194, 93, 55);
        public static Color HeroBrand = Color.FromArgb(255, 255, 225, 212);
        public static Color HeroSub = Color.FromArgb(255, 255, 235, 226);
        public static Color TabInactive = Color.FromArgb(162, 166, 180);
        public static Color Good = Color.FromArgb(110, 220, 150);
        public static Color Sep1Color = Color.FromArgb(53, 57, 67);
        public static Color Sep2Color = Color.FromArgb(45, 48, 56);
        public static Color PlaceholderA = Color.FromArgb(82, 64, 118);
        public static Color PlaceholderB = Color.FromArgb(39, 41, 49);
        public static Color IconBg = Color.FromArgb(53, 57, 67);
        public static Color IconNote = Color.FromArgb(212, 215, 224);
        public static Color FooterColor = Color.FromArgb(142, 146, 160);
        public static Color ButtonHover = Color.FromArgb(50, 53, 62);
        public static Color ButtonDown = Color.FromArgb(64, 68, 79);
        public static Color GripColor = Color.FromArgb(104, 108, 120);
        public static Color CoverNoteColor = Color.FromArgb(236, 226, 255);

        public static void ApplyThemeColors(bool light)
        {
            if (light)
            {
                Bg = Color.FromArgb(245, 239, 228);
                CardBg = Color.FromArgb(252, 248, 240);
                CardHover = Color.FromArgb(238, 230, 216);
                TextMain = Color.FromArgb(42, 36, 30);
                TextSub = Color.FromArgb(104, 94, 82);
                Accent = Color.FromArgb(196, 104, 52);
                OnAccent = Color.White;
                HeroFrom = UiTheme.Mix(Accent, Color.White, 0.05f);
                HeroTo = UiTheme.Mix(Accent, Color.Black, 0.24f);
                HeroBrand = Color.FromArgb(255, 255, 225, 212);
                HeroSub = Color.FromArgb(255, 255, 235, 226);
                TabInactive = Color.FromArgb(112, 100, 86);
                Good = Color.FromArgb(56, 142, 88);
                Sep1Color = Color.FromArgb(226, 217, 202);
                Sep2Color = Color.FromArgb(232, 224, 210);
                PlaceholderA = Color.FromArgb(232, 220, 200);
                PlaceholderB = Color.FromArgb(210, 198, 178);
                IconBg = Color.FromArgb(234, 226, 212);
                IconNote = Color.FromArgb(140, 126, 108);
                FooterColor = Color.FromArgb(140, 128, 112);
                ButtonHover = Color.FromArgb(236, 229, 215);
                ButtonDown = Color.FromArgb(226, 217, 200);
                GripColor = Color.FromArgb(190, 178, 160);
                CoverNoteColor = Color.FromArgb(165, 150, 132);
            }
            else
            {
                // Midnight blue: the dark theme uses a cool azure accent so it feels distinct from the warm cream theme.
                Bg = Color.FromArgb(20, 27, 39);
                CardBg = Color.FromArgb(31, 41, 57);
                CardHover = Color.FromArgb(43, 57, 77);
                TextMain = Color.FromArgb(244, 248, 255);
                TextSub = Color.FromArgb(188, 201, 220);
                Accent = Color.FromArgb(110, 168, 254);
                OnAccent = Color.FromArgb(9, 22, 40);
                HeroFrom = Color.FromArgb(38, 86, 170);
                HeroTo = Color.FromArgb(23, 52, 108);
                HeroBrand = Color.FromArgb(184, 213, 255);
                HeroSub = Color.FromArgb(216, 232, 255);
                TabInactive = Color.FromArgb(156, 170, 190);
                Good = Color.FromArgb(106, 224, 166);
                Sep1Color = Color.FromArgb(45, 60, 82);
                Sep2Color = Color.FromArgb(33, 45, 63);
                PlaceholderA = Color.FromArgb(60, 82, 140);
                PlaceholderB = Color.FromArgb(30, 42, 60);
                IconBg = Color.FromArgb(43, 57, 77);
                IconNote = Color.FromArgb(213, 224, 242);
                FooterColor = Color.FromArgb(140, 159, 184);
                ButtonHover = Color.FromArgb(28, 40, 57);
                ButtonDown = Color.FromArgb(45, 61, 84);
                GripColor = Color.FromArgb(105, 125, 150);
                CoverNoteColor = Color.FromArgb(231, 239, 252);
            }
        }

        static readonly string[] TabNamesZh = { "前后曲", "常接歌曲", "新歌", "下一首", "久未播放", "云端" };
        static readonly string[] TabNamesEn = { "Prev/Next", "Frequent", "New", "Next", "Long Ago", "Cloud" };
        private string[] tabNames = TabNamesZh;
        const int RowH = 66;
        const int RowCardH = 64;
        const int SearchRowH = 54;

        private readonly BuddyData data = new BuddyData();
        private System.Windows.Forms.Timer pollTimer;
        private System.Windows.Forms.Timer animTimer;
        private Snapshot snap = new Snapshot();
        private Track current;
        private bool playing;
        private long currentEntry;
        private Track selected;
        private HashSet<long> sessionPlayed = new HashSet<long>();
        private int tabIndex;
        private int page;
        private bool sameStyle = true;
        private int lastVersion = -1;
        private List<Rec> recs = new List<Rec>();
        private List<Occurrence> occList = new List<Occurrence>();
        private int occIndex = -1;
        private List<Track> searchResults = new List<Track>();
        private bool searchActive;
        private string lastQuery = "";
        private string emptyText = "";
        private List<CloudRecItem> cloudItems = new List<CloudRecItem>();
        private string cloudKey = "";
        private string cloudError = "";
        private bool cloudLoading;
        private bool cloudLoaded;
        private int cloudRequest;
        private int hoverRow = -1;
        private int hoverSearch = -1;
        private int hoverOcc = 0;
        private int rowsVisible = 5;
        private int searchVisibleRows = 5;
        private bool inited;
        private string lastSource = "";
        private readonly Rectangle[] tabRects = new Rectangle[8];
        private readonly Rectangle[] rowRects = new Rectangle[16];
        private readonly Rectangle[] searchRects = new Rectangle[16];
        private Rectangle occEarlierRect, occLaterRect, occPrevCard, occNextCard;
        private float ulX = -1f, ulW = 0f, contentOffset = 0f;

        private Label lblBrand, lblStatus, lblTitle, lblArtist, lblStyle, lblBpm, lblKey, lblTip, lblFooter;
        private Panel cover, sep1, sep2, tabs, content;
        private SmoothPanel searchPanel;
        private TextBox txtSearch;
        private Button btnBack, btnSearch, btnLive, btnSet, btnPin, btnSettings, btnClose, btnSameStyle, btnShuffle;
        private ContextMenuStrip styleMenu;
        private long menuTrackId;

        private Font fBrand, fTitle, fArtist, fBpm, fKey, fTab, fTabBold, fSub, fTip, fFoot, fNote;
        private Font fRowTitle, fRowArtist, fRowRight, fRowSub, fBigLabel;

        private Bitmap coverBmp;
        private readonly Dictionary<long, Bitmap> covers = new Dictionary<long, Bitmap>();

        // collapsed "penguin" mode
        private Bitmap penguinImage;
        private PictureBox penguinBox;
        private ToolTip toolTip;
        private bool collapsed;
        private bool lightTheme;
        private bool sizeAnimating;
        private Rectangle restoreBounds;
        private PenguinForm penguin;
        private bool penguinDragging;
        private Point penguinDragScreen;
        private Point penguinDragWin;
        private System.Windows.Forms.Timer sizeTimer;
        private SetForm setForm;
        private Rectangle animFromBounds, animToBounds;
        private int animStartTick;

        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        public BuddyForm()
        {
            Text = "HOW 2 DJ";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            ClientSize = new Size(420, 636);
            MinimumSize = new Size(420, 520);
            BackColor = Bg;
            DoubleBuffered = true;
            Font = new Font("Microsoft YaHei UI", 9F);

            fBrand = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            fTitle = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold);
            fArtist = new Font("Microsoft YaHei UI", 9.5F);
            fBpm = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold);
            fKey = new Font("Microsoft YaHei UI", 11F);
            fTab = new Font("Microsoft YaHei UI", 8.0F);
            fTabBold = new Font("Microsoft YaHei UI", 8.0F, FontStyle.Bold);
            fSub = new Font("Microsoft YaHei UI", 8.5F);
            fTip = new Font("Microsoft YaHei UI", 8.5F);
            fFoot = new Font("Microsoft YaHei UI", 7.5F);
            fNote = new Font("Segoe UI Symbol", 15F);
            fRowTitle = new Font("Microsoft YaHei UI", 11.5F, FontStyle.Bold);
            fRowArtist = new Font("Microsoft YaHei UI", 9.5F);
            fRowRight = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold);
            fRowSub = new Font("Microsoft YaHei UI", 9F);
            fBigLabel = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);

            // ---------- header ----------
            lblBrand = new Label();
            lblBrand.Text = "HOW 2 DJ";
            lblBrand.Font = fBrand;
            lblBrand.ForeColor = TextMain;
            lblBrand.AutoSize = true;
            lblBrand.Location = new Point(16, 11);
            Controls.Add(lblBrand);

            btnBack = MakeHeaderButton("‹ 返回查歌结果", 16, 9, 118);
            btnBack.Visible = false;
            btnBack.Click += delegate { ShowSearchPanel(); };
            btnSearch = MakeHeaderButton("查歌", 176, 9, 44);
            btnSearch.Click += delegate { if (searchActive) CloseSearchPanel(); else ShowSearchPanel(); };
            btnLive = MakeHeaderButton("回到现场", 224, 9, 66);
            btnLive.Visible = false;
            btnLive.Click += delegate { GoLive(); };
            btnSet = MakeHeaderButton("Set", 224, 9, 36);
            btnSet.Click += delegate { OpenSetManager(); };
            btnPin = MakeHeaderButton("置顶", 260, 9, 44);
            btnPin.Click += delegate
            {
                TopMost = !TopMost;
                UpdatePin();
                data.TopMost = TopMost;
                data.SaveState();
            };
            btnSettings = MakeHeaderButton("设置", 310, 9, 44);
            btnSettings.Click += delegate { OpenSettings(); };
            btnClose = MakeHeaderButton("✕", 360, 9, 44);
            btnClose.Click += delegate { Close(); };

            sep1 = new Panel();
            sep1.BackColor = Sep1Color;
            sep1.Location = new Point(16, 42);
            sep1.Size = new Size(388, 1);
            Controls.Add(sep1);

            lblStatus = new Label();
            lblStatus.Text = "○ 未在播放";
            lblStatus.Font = fSub;
            lblStatus.ForeColor = TextSub;
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(16, 50);
            Controls.Add(lblStatus);

            cover = new Panel();
            cover.Location = new Point(16, 70);
            cover.Size = new Size(64, 64);
            cover.Paint += CoverPaint;
            Controls.Add(cover);

            lblTitle = new Label();
            lblTitle.AutoSize = false;
            lblTitle.AutoEllipsis = true;
            lblTitle.Location = new Point(92, 62);
            lblTitle.Size = new Size(180, 30);
            lblTitle.Font = fTitle;
            lblTitle.ForeColor = TextMain;
            lblTitle.Text = "";
            Controls.Add(lblTitle);

            lblArtist = new Label();
            lblArtist.AutoSize = false;
            lblArtist.AutoEllipsis = true;
            lblArtist.Location = new Point(92, 94);
            lblArtist.Size = new Size(180, 22);
            lblArtist.Font = fArtist;
            lblArtist.ForeColor = TextSub;
            lblArtist.Text = "";
            Controls.Add(lblArtist);

            lblStyle = new Label();
            lblStyle.AutoSize = false;
            lblStyle.AutoEllipsis = true;
            lblStyle.Location = new Point(92, 118);
            lblStyle.Size = new Size(180, 18);
            lblStyle.Font = fSub;
            lblStyle.ForeColor = Accent;
            lblStyle.Text = "";
            lblStyle.Cursor = Cursors.Hand;
            Controls.Add(lblStyle);

            lblBpm = new Label();
            lblBpm.AutoSize = false;
            lblBpm.Location = new Point(276, 58);
            lblBpm.Size = new Size(128, 34);
            lblBpm.Font = fBpm;
            lblBpm.ForeColor = TextMain;
            lblBpm.TextAlign = ContentAlignment.MiddleRight;
            lblBpm.Text = "";
            Controls.Add(lblBpm);

            lblKey = new Label();
            lblKey.AutoSize = false;
            lblKey.Location = new Point(276, 94);
            lblKey.Size = new Size(128, 24);
            lblKey.Font = fKey;
            lblKey.ForeColor = TextMain;
            lblKey.TextAlign = ContentAlignment.MiddleRight;
            lblKey.Text = "";
            Controls.Add(lblKey);

            tabs = new Panel();
            tabs.Location = new Point(16, 144);
            tabs.Size = new Size(272, 34);
            tabs.BackColor = Bg;
            tabs.Paint += TabsPaint;
            tabs.MouseClick += TabsClick;
            Controls.Add(tabs);

            btnSameStyle = MakeHeaderButton("同曲风", 290, 148, 56);
            btnSameStyle.Click += delegate
            {
                sameStyle = !sameStyle;
                UpdateSameStyleButton();
                page = 0;
                RefreshList();
            };
            btnShuffle = MakeHeaderButton("换一组", 350, 148, 64);
            btnShuffle.Click += delegate
            {
                if (tabIndex == 5)
                {
                    if (!data.IsCloudLoggedIn) OpenCloud();
                    else ForceCloudRefresh();
                    return;
                }
                if (tabIndex == 0) return;
                page++;
                RefreshList();
            };

            sep2 = new Panel();
            sep2.BackColor = Sep2Color;
            sep2.Location = new Point(0, 182);
            sep2.Size = new Size(420, 1);
            Controls.Add(sep2);

            content = new SmoothPanel();
            content.Location = new Point(10, 188);
            content.Size = new Size(400, 340);
            content.BackColor = Bg;
            content.Paint += ContentPaint;
            content.MouseMove += ContentMouseMove;
            content.MouseLeave += ContentMouseLeave;
            content.MouseDown += ContentMouseDown;
            content.MouseClick += ContentMouseClick;
            content.MouseDoubleClick += ContentMouseDoubleClick;
            Controls.Add(content);

            searchPanel = new SmoothPanel();
            searchPanel.Location = new Point(10, 188);
            searchPanel.Size = new Size(400, 340);
            searchPanel.BackColor = Bg;
            searchPanel.Visible = false;
            searchPanel.Paint += SearchPaint;
            searchPanel.MouseMove += SearchMouseMove;
            searchPanel.MouseLeave += delegate { if (hoverSearch != -1) { hoverSearch = -1; searchPanel.Invalidate(); } };
            searchPanel.MouseClick += SearchClick;
            Controls.Add(searchPanel);

            txtSearch = new TextBox();
            txtSearch.Location = new Point(10, 26);
            txtSearch.Size = new Size(380, 30);
            txtSearch.BackColor = CardBg;
            txtSearch.ForeColor = TextMain;
            txtSearch.BorderStyle = BorderStyle.FixedSingle;
            txtSearch.Font = new Font("Microsoft YaHei UI", 10F);
            txtSearch.TextChanged += delegate { UpdateSearch(); };
            txtSearch.KeyDown += SearchKeyDown;
            searchPanel.Controls.Add(txtSearch);

            lblTip = new Label();
            lblTip.Location = new Point(16, 536);
            lblTip.Size = new Size(388, 56);
            lblTip.Font = fTip;
            lblTip.ForeColor = TextSub;
            lblTip.Text = "";
            Controls.Add(lblTip);

            lblFooter = new Label();
            lblFooter.Location = new Point(16, 604);
            lblFooter.Size = new Size(388, 18);
            lblFooter.Font = fFoot;
            lblFooter.ForeColor = FooterColor;
            lblFooter.AutoEllipsis = true;
            lblFooter.Text = Lang.S("HOW 2 DJ · 正在读取曲库…", "HOW 2 DJ · Loading library…");
            Controls.Add(lblFooter);

            BuildStyleMenu();
            lblStyle.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Right)
                {
                    Track b = BaseTrack();
                    if (b != null)
                    {
                        menuTrackId = b.Id;
                        styleMenu.Show(lblStyle, e.Location);
                    }
                }
            };

            AttachDrag(this);
            AttachDrag(lblStatus);
            AttachDrag(cover);
            AttachDrag(lblTitle);
            AttachDrag(lblArtist);
            AttachDrag(lblBpm);
            AttachDrag(lblKey);
            AttachDrag(sep1);
            AttachDrag(sep2);
            AttachDrag(lblTip);
            AttachDrag(lblFooter);

            // ---------- collapsed penguin mode ----------
            lblBrand.DoubleClick += delegate { if (!collapsed) Collapse(); };

            Shown += delegate { Init(); };
            FormClosing += delegate
            {
                if (pollTimer != null) pollTimer.Stop();
                if (animTimer != null) animTimer.Stop();
                if (sizeTimer != null) sizeTimer.Stop();
                if (penguin != null)
                {
                    penguin.AllowClose = true;
                    try { if (!penguin.IsDisposed) penguin.Close(); } catch { }
                }
                data.TopMost = TopMost;
                if (collapsed)
                {
                    data.PosX = restoreBounds.X;
                    data.PosY = restoreBounds.Y;
                    data.WinW = restoreBounds.Width;
                    data.WinH = restoreBounds.Height;
                }
                else
                {
                    data.PosX = Left;
                    data.PosY = Top;
                    data.WinW = ClientSize.Width;
                    data.WinH = ClientSize.Height;
                }
                data.SaveState();
            };
            LayoutControls();
        }

        // ---------- collapse / expand ----------
        private void Collapse()
        {
            if (collapsed) return;
            if (searchActive) CloseSearchPanel();
            restoreBounds = new Rectangle(Left, Top, ClientSize.Width, ClientSize.Height);
            collapsed = true;
            if (penguin == null)
            {
                penguin = new PenguinForm();
                penguin.ExpandRequested += delegate { Expand(); };
                penguin.CloseRequested += delegate
                {
                    penguin.AllowClose = true;
                    Application.Exit();
                };
            }
            penguin.TopMost = TopMost;
            penguin.Location = new Point(Left, Top);
            penguin.Show();
            penguin.FadeIn();
            Visible = false;
        }

        private void Expand()
        {
            if (!collapsed) return;
            collapsed = false;
            Point loc = penguin.Location;
            penguin.Hide();
            Rectangle wa = Screen.FromPoint(loc).WorkingArea;
            int w = Math.Max(420, restoreBounds.Width);
            int h = Math.Max(520, restoreBounds.Height);
            if (w > wa.Width) w = wa.Width;
            if (h > wa.Height) h = wa.Height;
            int x = loc.X, y = loc.Y;
            if (x + w > wa.Right) x = wa.Right - w;
            if (y + h > wa.Bottom) y = wa.Bottom - h;
            if (x < wa.Left) x = wa.Left;
            if (y < wa.Top) y = wa.Top;
            MinimumSize = new Size(420, 520);
            ClientSize = new Size(w, h);
            Location = new Point(x, y);
            Visible = true;
            UpdateRegion();
            LayoutControls();
            contentOffset = 6F;
            StartAnim();
            RefreshList();
            UpdateNowPlaying();
        }

        private void SetNormalControlsVisible(bool v)
        {
            btnSearch.Visible = v;
            btnPin.Visible = v;
            btnClose.Visible = v;
            sep1.Visible = v;
            lblStatus.Visible = v;
            cover.Visible = v;
            lblTitle.Visible = v;
            lblArtist.Visible = v;
            lblStyle.Visible = v;
            lblBpm.Visible = v;
            lblKey.Visible = v;
            tabs.Visible = v;
            btnSameStyle.Visible = v;
            btnShuffle.Visible = v;
            sep2.Visible = v;
            content.Visible = v;
            lblTip.Visible = v;
            lblFooter.Visible = v;
            searchPanel.Visible = false;
            if (v)
            {
                UpdateHeaderMode();
            }
            else
            {
                lblBrand.Visible = false;
                btnBack.Visible = false;
                btnLive.Visible = false;
            }
        }

        private void StartBoundsAnim(Rectangle from, Rectangle to)
        {
            animFromBounds = from;
            animToBounds = to;
            animStartTick = Environment.TickCount;
            sizeAnimating = true;
            if (sizeTimer != null)
            {
                sizeTimer.Stop();
                sizeTimer.Start();
            }
        }

        private void SizeTick()
        {
            if (!sizeAnimating) { sizeTimer.Stop(); return; }
            double t = (Environment.TickCount - animStartTick) / 170.0;
            if (t > 1) t = 1;
            if (t < 0) t = 0;
            double e = 1 - Math.Pow(1 - t, 3);
            int x = (int)Math.Round(animFromBounds.X + (animToBounds.X - animFromBounds.X) * e);
            int y = (int)Math.Round(animFromBounds.Y + (animToBounds.Y - animFromBounds.Y) * e);
            int w = (int)Math.Round(animFromBounds.Width + (animToBounds.Width - animFromBounds.Width) * e);
            int h = (int)Math.Round(animFromBounds.Height + (animToBounds.Height - animFromBounds.Height) * e);
            Bounds = new Rectangle(x, y, w, h);
            UpdateRegion();
            if (t >= 1)
            {
                sizeAnimating = false;
                sizeTimer.Stop();
                if (!collapsed)
                {
                    penguinBox.Visible = false;
                    MinimumSize = new Size(420, 520);
                    SetNormalControlsVisible(true);
                    LayoutControls();
                    UpdateRegion();
                    contentOffset = 6F;
                    StartAnim();
                }
            }
        }

        // ---------- resizing ----------
        protected override void WndProc(ref Message m)
        {
            const int WM_NCHITTEST = 0x84;
            if (m.Msg == WM_NCHITTEST)
            {
                base.WndProc(ref m);
                if (collapsed) return;
                if ((int)m.Result == 1)
                {
                    long lp = m.LParam.ToInt64();
                    int x = (short)(lp & 0xFFFF);
                    int y = (short)((lp >> 16) & 0xFFFF);
                    Point p = PointToClient(new Point(x, y));
                    int edge = 7;
                    bool left = p.X < edge;
                    bool right = p.X >= ClientSize.Width - edge;
                    bool top = p.Y < edge;
                    bool bottom = p.Y >= ClientSize.Height - edge;
                    if (top && left) { m.Result = (IntPtr)13; return; }
                    if (top && right) { m.Result = (IntPtr)14; return; }
                    if (bottom && left) { m.Result = (IntPtr)16; return; }
                    if (bottom && right) { m.Result = (IntPtr)17; return; }
                    if (left) { m.Result = (IntPtr)10; return; }
                    if (right) { m.Result = (IntPtr)11; return; }
                    if (top) { m.Result = (IntPtr)12; return; }
                    if (bottom) { m.Result = (IntPtr)15; return; }
                }
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (!inited) return;
            UpdateRegion();
            if (collapsed || sizeAnimating) return;
            data.WinW = ClientSize.Width;
            data.WinH = ClientSize.Height;
            LayoutControls();
            // moving/resizing controls leaves old pixels behind unless the whole
            // window is invalidated; force a synchronous full repaint while sizing
            Invalidate(true);
            Update();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (collapsed) return;
            using (Pen p = new Pen(GripColor, 1.4F))
            {
                int w = ClientSize.Width;
                int h = ClientSize.Height;
                e.Graphics.DrawLine(p, w - 15, h - 5, w - 5, h - 15);
                e.Graphics.DrawLine(p, w - 9, h - 5, w - 5, h - 9);
            }
        }

        private void UpdateRegion()
        {
            try
            {
                int w = Math.Max(1, ClientSize.Width);
                int h = Math.Max(1, ClientSize.Height);
                float radius;
                if (collapsed || sizeAnimating)
                {
                    // grow the corner radius as the window shrinks toward the penguin square,
                    // so it lands on a near-circular icon shape
                    float mn = Math.Min(w, h);
                    float t = (420F - mn) / (420F - 132F);
                    if (t < 0F) t = 0F;
                    if (t > 1F) t = 1F;
                    float maxR = mn * 0.48F;
                    radius = 14F + (maxR - 14F) * t;
                    if (radius > maxR) radius = maxR;
                    if (radius < 14F) radius = 14F;
                    if (radius > 14F && !sizeAnimating) radius = maxR;
                }
                else radius = 14F;
                using (GraphicsPath gp = RoundedPath(new RectangleF(0, 0, w, h), radius))
                    Region = new Region(gp);
            }
            catch { }
        }

        private void LayoutControls()
        {
            int W = ClientSize.Width;
            int H = ClientSize.Height;
            if (Lang.En)
            {
                btnClose.Location = new Point(W - 60, 9);
                btnSettings.Location = new Point(W - 128, 9);
                btnPin.Location = new Point(W - 198, 9);
                btnLive.Location = new Point(W - 252, 9);
                btnSearch.Location = new Point(W - 314, 9);
            }
            else
            {
                btnClose.Location = new Point(W - 60, 9);
                btnSettings.Location = new Point(W - 110, 9);
                btnPin.Location = new Point(W - 160, 9);
                btnLive.Location = new Point(W - 232, 9);
                btnSearch.Location = new Point(W - 282, 9);
            }
            btnSet.Location = btnLive.Location;
            btnSet.Size = new Size(36, 24);
            lblTitle.Width = W - 242;
            lblArtist.Width = W - 242;
            // the style line sits below the BPM/key labels, so it can use the full width
            lblStyle.Width = W - 108;
            lblBpm.Location = new Point(W - 144, 58);
            lblKey.Location = new Point(W - 144, 94);
            tabs.Width = Math.Max(272, W - 156);
            btnSameStyle.Location = new Point(W - 134, 148);
            btnShuffle.Location = new Point(W - 72, 148);
            sep1.Width = W - 32;
            sep2.Width = W;
            content.Location = new Point(10, 188);
            content.Size = new Size(W - 20, H - 296);
            searchPanel.Location = content.Location;
            searchPanel.Size = content.Size;
            txtSearch.Width = searchPanel.Width - 20;
            lblTip.Location = new Point(16, H - 100);
            lblTip.Width = W - 32;
            lblFooter.Location = new Point(16, H - 32);
            lblFooter.Width = W - 50;

            int rc = Math.Max(1, (content.Height - 2) / RowH);
            int sc = Math.Max(1, (searchPanel.Height - 60) / SearchRowH);
            bool changed = rc != rowsVisible || sc != searchVisibleRows;
            rowsVisible = rc;
            searchVisibleRows = sc;
            if (inited && changed)
            {
                RefreshList();
                if (searchActive) UpdateSearch();
            }
        }

        private Track BaseTrack()
        {
            return selected != null ? selected : current;
        }

        private Button MakeHeaderButton(string text, int x, int y, int w)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, 24);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = ButtonHover;
            b.FlatAppearance.MouseDownBackColor = ButtonDown;
            b.BackColor = Bg;
            b.ForeColor = TextSub;
            b.Font = fSub;
            b.TabStop = false;
            b.Cursor = Cursors.Hand;
            Controls.Add(b);
            return b;
        }

        private void AttachDrag(Control c)
        {
            c.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                ReleaseCapture();
                SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                // shape is controlled by the window Region; telling DWM to add its own
                // rounded frame leaves a light outline / ghost corners around a circular
                // collapsed penguin, so disable that frame and its border color.
                int round = 1;
                DwmSetWindowAttribute(Handle, 33, ref round, 4);
                int noBorder = unchecked((int)0xFFFFFFFE);
                DwmSetWindowAttribute(Handle, 34, ref noBorder, 4);
                int dark = 1;
                DwmSetWindowAttribute(Handle, 20, ref dark, 4);
            }
            catch { }
        }

        private void Init()
        {
            data.Load();
            lastSource = data.Source;
            Lang.En = data.Language == "en";
            ApplyLanguage(false);
            lightTheme = data.LightTheme;
            ApplyTheme(lightTheme, false);
            if (data.WinW >= 420 && data.WinH >= 520)
            {
                Rectangle wa0 = Screen.PrimaryScreen.WorkingArea;
                int w = Math.Min(data.WinW, Math.Max(420, wa0.Width - 20));
                int h = Math.Min(data.WinH, Math.Max(520, wa0.Height - 20));
                ClientSize = new Size(w, h);
            }
            UpdateRegion();
            LayoutControls();
            TopMost = data.TopMost;
            UpdatePin();
            UpdateSameStyleButton();

            Point loc;
            if (data.PosX >= 0 && data.PosY >= 0 && IsVisibleLocation(data.PosX, data.PosY))
                loc = new Point(data.PosX, data.PosY);
            else
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                loc = new Point(wa.Right - Width - 24, wa.Top + 90);
            }
            Location = loc;

            animTimer = new System.Windows.Forms.Timer();
            animTimer.Interval = 16;
            animTimer.Tick += delegate { AnimTick(); };

            sizeTimer = new System.Windows.Forms.Timer();
            sizeTimer.Interval = 15;
            sizeTimer.Tick += delegate { SizeTick(); };

            pollTimer = new System.Windows.Forms.Timer();
            pollTimer.Interval = data.IsRekordbox ? 300 : 1000;
            pollTimer.Tick += delegate { DoPoll(); };
            pollTimer.Start();
            inited = true;
            DoPoll();
        }

        private bool IsVisibleLocation(int x, int y)
        {
            Rectangle r = new Rectangle(x, y, Width, Height);
            foreach (Screen s in Screen.AllScreens)
                if (s.WorkingArea.IntersectsWith(r)) return true;
            return false;
        }

        private void UpdatePin()
        {
            btnPin.Text = TopMost ? Lang.S("已置顶", "Pinned") : Lang.S("置顶", "Pin");
            btnPin.ForeColor = TopMost ? Accent : TextSub;
            if (penguin != null) penguin.TopMost = TopMost;
        }

        // Applies the current Lang.En value to every text in the main window.
        private void ApplyLanguage(bool save)
        {
            data.Language = Lang.En ? "en" : "zh";
            tabNames = Lang.En ? TabNamesEn : TabNamesZh;
            float tabSize = Lang.En ? 7.5F : 8.0F;
            if (fTab != null) fTab.Dispose();
            if (fTabBold != null) fTabBold.Dispose();
            fTab = new Font("Microsoft YaHei UI", tabSize);
            fTabBold = new Font("Microsoft YaHei UI", tabSize, FontStyle.Bold);
            btnBack.Text = Lang.S("‹ 返回查歌结果", "‹ Back");
            btnSearch.Text = Lang.S("查歌", "Search");
            btnLive.Text = Lang.S("回到现场", "Live");
            btnSet.Text = "Set";
            btnSet.Size = new Size(36, 24);
            btnSettings.Text = Lang.S("设置", "Settings");
            btnClose.Text = "✕";
            btnSameStyle.Text = Lang.S("同曲风", "Style");
            btnShuffle.Text = Lang.S("换一组", "More");
            if (Lang.En)
            {
                btnBack.Size = new Size(88, 24);
                btnSearch.Size = new Size(56, 24);
                btnLive.Size = new Size(48, 24);
                btnPin.Size = new Size(64, 24);
                btnSettings.Size = new Size(62, 24);
                btnClose.Size = new Size(44, 24);
            }
            else
            {
                btnBack.Size = new Size(118, 24);
                btnSearch.Size = new Size(44, 24);
                btnLive.Size = new Size(66, 24);
                btnPin.Size = new Size(44, 24);
                btnSettings.Size = new Size(44, 24);
                btnClose.Size = new Size(44, 24);
            }
            BuildStyleMenu();
            LayoutControls();
            UpdateHeaderMode();
            UpdatePin();
            UpdateSameStyleButton();
            UpdateTabTools();
            UpdateNowPlaying();
            if (inited)
            {
                RefreshList();
                if (searchActive) UpdateSearch();
                UpdateTip();
            }
            if (setForm != null && !setForm.IsDisposed) setForm.ApplyLanguageFromMain();
            Invalidate(true);
            if (save) data.SaveState();
        }

        public void SetThemeFromSettings(bool light)
        {
            ApplyTheme(light, true);
        }

        private void ApplyTheme(bool light, bool save)
        {
            lightTheme = light;
            ApplyThemeColors(light);
            BackColor = Bg;
            lblBrand.ForeColor = TextMain;
            lblTitle.ForeColor = TextMain;
            lblArtist.ForeColor = TextSub;
            lblStyle.ForeColor = Accent;
            lblBpm.ForeColor = TextMain;
            lblKey.ForeColor = TextMain;
            lblTip.ForeColor = TextSub;
            lblFooter.ForeColor = FooterColor;
            sep1.BackColor = Sep1Color;
            sep2.BackColor = Sep2Color;
            cover.BackColor = Bg;
            tabs.BackColor = Bg;
            content.BackColor = Bg;
            searchPanel.BackColor = Bg;
            txtSearch.BackColor = CardBg;
            txtSearch.ForeColor = TextMain;
            Button[] btns = { btnBack, btnSearch, btnLive, btnSet, btnPin, btnSettings, btnClose, btnSameStyle, btnShuffle };
            foreach (Button b in btns)
            {
                b.BackColor = Bg;
                b.ForeColor = TextSub;
                b.FlatAppearance.MouseOverBackColor = ButtonHover;
                b.FlatAppearance.MouseDownBackColor = ButtonDown;
            }
            UpdatePin();
            UpdateSameStyleButton();
            UpdateNowPlaying();
            if (snap != null && !string.IsNullOrEmpty(snap.Error)) ShowPollError();
            tabs.Invalidate();
            content.Invalidate();
            cover.Invalidate();
            searchPanel.Invalidate();
            Invalidate(true);
            if (setForm != null && !setForm.IsDisposed) setForm.ApplyThemeFromMain();
            if (save)
            {
                data.LightTheme = light;
                data.SaveState();
            }
        }

        private void OpenSettings()
        {
            using (SettingsForm sf = new SettingsForm(data,
                delegate(bool light) { ApplyTheme(light, true); },
                delegate(bool en) { Lang.En = en; ApplyLanguage(true); }))
            {
                sf.ShowDialog(this);
                if (sf.OpenCloudRequested) OpenCloud();
            }
            DoPoll();
            RefreshList();
            UpdateNowPlaying();
            Invalidate(true);
        }

        private void OpenCloud()
        {
            using (CloudForm cf = new CloudForm(data,
                delegate(bool light) { ApplyTheme(light, true); },
                delegate(bool en) { Lang.En = en; ApplyLanguage(true); }))
            {
                cf.ShowDialog(this);
            }
            TopMost = data.TopMost;
            UpdatePin();
            if (data.WinW >= 420 && data.WinH >= 520)
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                int w = Math.Min(data.WinW, Math.Max(420, wa.Width - 20));
                int h = Math.Min(data.WinH, Math.Max(520, wa.Height - 20));
                if (ClientSize.Width != w || ClientSize.Height != h)
                {
                    ClientSize = new Size(w, h);
                    UpdateRegion();
                    LayoutControls();
                    UpdateNowPlaying();
                }
            }
            cloudRequest++;
            cloudLoading = false;
            cloudLoaded = false;
            cloudKey = "";
            cloudError = "";
            cloudItems.Clear();
            DoPoll();
            UpdateNowPlaying();
            RefreshList();
            UpdateTabTools();
            Invalidate(true);
        }

        private void OpenSetManager()
        {
            if (setForm != null && !setForm.IsDisposed)
            {
                setForm.Activate();
                return;
            }
            setForm = new SetForm(data,
                delegate { return BaseTrack(); },
                delegate { OpenCloud(); });
            setForm.FormClosed += delegate { setForm = null; };
            setForm.Show(this);
        }

        private void UpdateSameStyleButton()
        {
            btnSameStyle.Text = Lang.S("同曲风", "Style");
            btnSameStyle.ForeColor = sameStyle ? Accent : TextSub;
        }

        private void UpdateTabTools()
        {
            bool cloud = tabIndex == 5;
            btnSameStyle.Visible = !cloud;
            if (cloud)
                btnShuffle.Text = data.IsCloudLoggedIn ? Lang.S("刷新", "Refresh") : Lang.S("登录", "Sign in");
            else
                btnShuffle.Text = Lang.S("换一组", "More");
        }

        private void UpdateHeaderMode()
        {
            bool sel = selected != null;
            lblBrand.Visible = !sel;
            btnBack.Visible = sel;
            btnLive.Visible = sel;
            btnSet.Visible = !sel;
        }

        private void BuildStyleMenu()
        {
            if (styleMenu != null)
            {
                try { styleMenu.Dispose(); } catch { }
            }
            styleMenu = new ContextMenuStrip();
            foreach (string st in Styles.All)
            {
                string style = st;
                ToolStripMenuItem mi = new ToolStripMenuItem(Lang.StyleName(st));
                mi.Click += delegate { ApplyStyle(menuTrackId, style); };
                styleMenu.Items.Add(mi);
            }
            styleMenu.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem auto = new ToolStripMenuItem(Lang.S("自动判断", "Auto-detect"));
            auto.Click += delegate { ApplyStyle(menuTrackId, ""); };
            styleMenu.Items.Add(auto);
        }

        private void ApplyStyle(long id, string style)
        {
            if (id <= 0) return;
            data.SetStyle(id, style);
            UpdateNowPlaying();
            RefreshList();
        }

        private Bitmap GetThumb(Track t)
        {
            if (t == null) return null;
            Bitmap bmp;
            if (covers.TryGetValue(t.Id, out bmp)) return bmp;
            bmp = CoverArt.LoadSquare(t.FilePath, 128);
            if (bmp != null) covers[t.Id] = bmp;
            return bmp;
        }

        private void LoadCover()
        {
            coverBmp = GetThumb(BaseTrack());
            cover.Invalidate();
        }

        private void StartAnim()
        {
            if (animTimer != null && !animTimer.Enabled) animTimer.Start();
        }

        private void AnimTick()
        {
            bool active = false;
            if (tabRects[tabIndex].Width > 0)
            {
                float tx = tabRects[tabIndex].X;
                float tw = tabRects[tabIndex].Width;
                ulX += (tx - ulX) * 0.35F;
                ulW += (tw - ulW) * 0.35F;
                if (Math.Abs(tx - ulX) < 0.4F) ulX = tx;
                if (Math.Abs(tw - ulW) < 0.4F) ulW = tw;
                if (Math.Abs(tx - ulX) >= 0.4F || Math.Abs(tw - ulW) >= 0.4F) active = true;
            }
            if (contentOffset > 0.25F)
            {
                contentOffset *= 0.6F;
                active = true;
            }
            else contentOffset = 0F;
            tabs.Invalidate();
            content.Invalidate();
            if (!active) animTimer.Stop();
        }

        private void DoPoll()
        {
            try
            {
                snap = data.Poll();
                int wantedInterval = data.IsRekordbox ? 300 : 1000;
                if (pollTimer != null && pollTimer.Interval != wantedInterval) pollTimer.Interval = wantedInterval;
                if (snap.Error.Length > 0)
                {
                    ShowPollError();
                    return;
                }
                if (lastSource != data.Source)
                {
                    lastSource = data.Source;
                    selected = null;
                    current = null;
                    currentEntry = 0;
                    occIndex = -1;
                    page = 0;
                    covers.Clear();
                    if (searchActive) CloseSearchPanel();
                }
                sessionPlayed = snap.SessionPlayed;
                Track oldBase = BaseTrack();
                bool curChanged = snap.CurrentEntry != currentEntry;
                current = snap.Current;
                playing = snap.Playing;
                currentEntry = snap.CurrentEntry;
                Track newBase = BaseTrack();
                // compare by track id: the periodic library reload recreates Track
                // objects, which must not be mistaken for a different song
                bool baseChanged = (oldBase == null) != (newBase == null) ||
                    (oldBase != null && newBase != null && oldBase.Id != newBase.Id);

                UpdateNowPlaying();
                bool dataChanged = data.DataVersion != lastVersion;
                lastVersion = data.DataVersion;
                if (baseChanged || dataChanged || curChanged)
                {
                    if (baseChanged) { occIndex = -1; page = 0; contentOffset = 8F; StartAnim(); }
                    LoadCover();
                    RefreshList();
                }
                else UpdateTip();

                ShowPollOkFooter();
            }
            catch (Exception ex)
            {
                lblTip.Text = Lang.S("出错：", "Error: ") + ex.Message;
            }
        }

        private Color ErrorInk()
        {
            return lightTheme ? Color.FromArgb(176, 55, 45) : Color.FromArgb(255, 128, 112);
        }

        private void ShowPollError()
        {
            string msg = snap != null ? (snap.Error ?? "") : "";
            lblTip.ForeColor = ErrorInk();
            lblTip.Text = Lang.S("读取 " + data.SourceName + " 数据失败：" + msg + "。请确认已安装对应软件，并在「设置」中检查曲库位置。",
                "Could not read " + data.SourceName + " data: " + msg + ". Check that the software is installed and verify the library path in Settings.");
            lblFooter.Text = Lang.S("HOW 2 DJ · " + data.SourceName + " 曲库暂不可用 · 请在「设置」中检查曲库位置",
                "HOW 2 DJ · " + data.SourceName + " library unavailable · Check the library path in Settings");
        }

        private void ShowPollOkFooter()
        {
            lblTip.ForeColor = TextSub;
            lblFooter.Text = Lang.S("HOW 2 DJ · " + data.SourceName + " · 已加载 " + data.Library.Count + " 首 · 双击标题变企鹅 · 右键改曲风",
                "HOW 2 DJ · " + data.SourceName + " · " + data.Library.Count + " tracks · Double-click title for penguin · Right-click style");
            if (data.Library.Count == 0) lblFooter.Text = Lang.S("HOW 2 DJ · 正在读取 " + data.SourceName + " 曲库…", "HOW 2 DJ · Loading " + data.SourceName + " library…");
        }

        private void UpdateNowPlaying()
        {
            Track t = BaseTrack();
            if (t == null)
            {
                lblStatus.Text = Lang.S("○ 未在播放", "○ Not playing");
                lblStatus.ForeColor = TextSub;
                lblTitle.Text = Lang.S("等待播放…", "Waiting for a track…");
                lblArtist.Text = Lang.S("在 " + data.SourceName + " 里播放一首歌后会自动显示", "Will appear once you play a track in " + data.SourceName);
                lblBpm.Text = "";
                lblKey.Text = "";
                lblStyle.Text = "";
                return;
            }
            if (selected != null)
            {
                lblStatus.Text = Lang.S("◉ 所选歌曲 · 非实时", "◉ Selected track · not live");
                lblStatus.ForeColor = Accent;
            }
            else if (playing)
            {
                lblStatus.Text = snap.PlayingDecks > 1 ? Lang.S("● 双 Deck 混音中", "● Both decks playing") : Lang.S("● 正在播放", "● Now playing");
                lblStatus.ForeColor = Good;
            }
            else
            {
                lblStatus.Text = Lang.S("○ 上一次播放", "○ Last played");
                lblStatus.ForeColor = TextSub;
            }
            lblTitle.Text = t.Name;
            lblArtist.Text = t.Artist;
            lblBpm.Text = t.Bpm > 0 ? string.Format("{0:0.#} BPM", t.Bpm) : "";
            lblKey.Text = string.IsNullOrEmpty(t.Camelot) ? t.Key : t.Key + " · " + t.Camelot;
            lblStyle.Text = Lang.S("曲风：", "Style: ") + Lang.StyleName(t.Style) + Lang.S("（右键可改）", " · right-click");
        }

        private void UpdateTip()
        {
            if (snap != null && !string.IsNullOrEmpty(snap.Error))
            {
                ShowPollError();
                return;
            }
            lblTip.ForeColor = TextSub;
            Track b = BaseTrack();
            if (tabIndex == 5)
            {
                UpdateCloudTip(b);
                return;
            }
            if (b == null)
            {
                lblTip.Text = Lang.S("打开 " + data.SourceName + " 并播放歌曲后，这里会自动显示当前歌曲、BPM/调性和接歌建议。",
                    "Open " + data.SourceName + " and play a track; the current song, BPM/key and cue suggestions will show here.");
                return;
            }
            string ck = b.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            long toAsset;
            if (data.LastTarget.TryGetValue(ck, out toAsset) && toAsset > 0)
            {
                double sec;
                data.LastSec.TryGetValue(ck, out sec);
                Track t;
                string name = data.ById.TryGetValue(toAsset, out t) ? t.Name : ("#" + toAsset);
                lblTip.Text = Lang.S("上次接点：在这首歌 " + BuddyData.FormatSec((long)sec) + " 处接入了《" + name + "》。接歌点会随每次混音自动更新。",
                    "Last cue: mixed into “" + name + "” at " + BuddyData.FormatSec((long)sec) + " on this track. Updates with each mix.");
            }
            else
            {
                lblTip.Text = Lang.S("还没有接歌记录。下一次接歌时，接歌位置会自动记在这里。",
                    "No mix recorded yet — your next cue point will be saved here automatically.");
            }
        }

        private void RefreshList()
        {
            Track b = BaseTrack();
            UpdateTabTools();
            hoverRow = -1;
            hoverOcc = 0;
            if (b == null)
            {
                recs.Clear();
                occList.Clear();
                emptyText = Lang.S("正在等待 " + data.SourceName + " 播放歌曲…", "Waiting for " + data.SourceName + " to play a track…");
                content.Invalidate();
                UpdateTip();
                return;
            }
            if (tabIndex == 0)
            {
                recs.Clear();
                occList = new List<Occurrence>(data.GetOccurrences(b.Id));
                if (occList.Count == 0) occIndex = -1;
                else if (occIndex < 0 || occIndex >= occList.Count) occIndex = PreferredOccurrenceIndex(occList);
                emptyText = Lang.S("这首歌还没有前后曲记录，接歌后这里会自动出现", "No previous/next records for this track yet — they'll appear after you mix.");
            }
            else if (tabIndex == 5)
            {
                occList.Clear();
                RefreshCloudList(b);
            }
            else
            {
                occList.Clear();
                int dtab = tabIndex - 1;
                recs = data.Recommend(dtab, b, ref page, sessionPlayed, sameStyle, rowsVisible);
                if (tabIndex == 1) emptyText = Lang.S("这首歌还没有接歌记录，接歌后会自动记住", "No transition history for this track yet — it will be remembered after you mix.");
                else if (tabIndex == 2) emptyText = sameStyle ? Lang.S("同曲风下暂无新歌", "No new tracks in this style") : Lang.S("暂无新歌", "No new tracks");
                else if (tabIndex == 3) emptyText = sameStyle ? Lang.S("同曲风下没有合适的下一首，可关闭“同曲风”查看全部", "No good next track in this style — turn off “Style” to see all") : Lang.S("暂无推荐", "No recommendations");
                else emptyText = Lang.S("暂无推荐", "No recommendations");
            }
            content.Invalidate();
            UpdateTip();
        }

        // Prefer the latest occurrence that has both sides, so a track that
        // was most recently the last track of a session still shows the
        // previous/next pair from its last complete occurrence.
        private static int PreferredOccurrenceIndex(List<Occurrence> list)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i].PrevId != 0 && list[i].NextId != 0) return i;
            }
            return list.Count - 1;
        }

        private void RefreshCloudList(Track b)
        {
            recs.Clear();
            if (!data.IsCloudLoggedIn)
            {
                cloudLoading = false;
                cloudLoaded = false;
                cloudKey = "";
                cloudError = "";
                cloudItems = new List<CloudRecItem>();
                emptyText = Lang.S("登录后查看全球接歌推荐", "Sign in to see global transition suggestions");
                return;
            }
            if (b == null)
            {
                emptyText = Lang.S("等待播放歌曲…", "Waiting for a track…");
                return;
            }
            string key = b.CloudKey ?? "";
            if (key.Length == 0)
            {
                emptyText = Lang.S("这首歌暂时无法生成云端曲目 ID", "This track has no cloud ID yet");
                return;
            }
            if (cloudKey == key && cloudLoaded && cloudError.Length == 0)
            {
                BuildCloudRecs();
                return;
            }
            if (cloudKey == key && cloudError.Length > 0)
            {
                emptyText = cloudError;
                return;
            }
            if (cloudLoading && cloudKey == key)
            {
                emptyText = Lang.S("正在读取云端推荐…", "Loading cloud suggestions…");
                return;
            }
            StartCloudFetch(key);
            emptyText = Lang.S("正在读取云端推荐…", "Loading cloud suggestions…");
        }

        private void StartCloudFetch(string key)
        {
            cloudKey = key;
            cloudError = "";
            cloudLoading = true;
            cloudLoaded = false;
            cloudItems = new List<CloudRecItem>();
            int req = ++cloudRequest;
            string token = data.CloudAccessToken;
            if (data.CloudExpiresAt <= data.UnixNow() + 60)
            {
                string err;
                if (!data.CloudEnsureToken(out err))
                {
                    cloudLoading = false;
                    cloudError = Lang.S("云端登录已失效：", "Cloud session expired: ") + err;
                    emptyText = cloudError;
                    return;
                }
                token = data.CloudAccessToken;
            }
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                string err;
                List<CloudRecItem> list;
                try { list = new CloudClient(token).GetRecommendations(key, 8, out err); }
                catch (Exception ex) { list = new List<CloudRecItem>(); err = ex.Message; }
                try
                {
                    if (IsDisposed) return;
                    BeginInvoke(new Action(delegate
                    {
                        if (req != cloudRequest) return;
                        cloudLoading = false;
                        cloudLoaded = true;
                        cloudItems = list ?? new List<CloudRecItem>();
                        cloudError = err ?? "";
                        if (cloudKey != key) return;
                        if (tabIndex == 5 && data.IsCloudLoggedIn)
                        {
                            BuildCloudRecs();
                            content.Invalidate();
                            UpdateTip();
                        }
                    }));
                }
                catch { }
            });
        }

        private void BuildCloudRecs()
        {
            recs = new List<Rec>();
            foreach (CloudRecItem ci in cloudItems)
            {
                Track t = data.FindByCloudKey(ci.NextTrackKey);
                bool missing = t == null;
                if (missing)
                {
                    t = new Track();
                    t.Id = 0;
                    t.Name = string.IsNullOrEmpty(ci.Title) ? Lang.S("未知曲目", "Unknown track") : ci.Title;
                    t.Artist = Lang.S("歌曲缺失 · ", "Missing · ") + (ci.Artist ?? "");
                    t.Bpm = ci.Bpm;
                    t.Key = ci.Key ?? "";
                    t.Camelot = Harmony.ToCamelot(t.Key);
                    t.CloudKey = ci.NextTrackKey;
                }
                Rec r = new Rec();
                r.Track = t;
                string s;
                string avg = ci.AvgSeconds >= 0 ? BuddyData.FormatSec((long)Math.Round(ci.AvgSeconds)) : "";
                if (avg.Length > 0)
                    s = Lang.S(ci.DjCount + " 位 DJ · 平均 " + avg, ci.DjCount + " DJs · avg " + avg);
                else
                    s = Lang.S(ci.DjCount + " 位 DJ · " + ci.Count + " 次", ci.DjCount + " DJs · " + ci.Count + " mixes");
                r.Sub = s;
                r.HistoryCount = (int)Math.Min(int.MaxValue, ci.Count);
                recs.Add(r);
            }
            emptyText = Lang.S("这首歌还没有其他 DJ 的云端接歌记录", "No global transitions for this track yet");
        }

        private void ForceCloudRefresh()
        {
            if (!data.IsCloudLoggedIn)
            {
                OpenCloud();
                return;
            }
            cloudRequest++;
            cloudLoading = false;
            cloudLoaded = false;
            cloudKey = "";
            cloudError = "";
            if (tabIndex == 5) RefreshList();
            UpdateTabTools();
        }

        private void UpdateCloudTip(Track b)
        {
            if (!data.IsCloudLoggedIn)
            {
                lblTip.Text = Lang.S("登录后可以查看其他 DJ 在这首歌之后常接什么、平均在什么位置接入。",
                    "Sign in to see what other DJs mix into after this track and where.");
                return;
            }
            if (b == null)
            {
                lblTip.Text = Lang.S("播放歌曲后，这里会显示云端接歌推荐。", "Play a track to see global transition suggestions.");
                return;
            }
            if (cloudLoading)
            {
                lblTip.Text = Lang.S("正在读取云端推荐…", "Loading cloud suggestions…");
                return;
            }
            if (cloudError.Length > 0)
            {
                lblTip.Text = Lang.S("云端读取失败：", "Cloud request failed: ") + cloudError;
                return;
            }
            if (cloudItems.Count > 0)
            {
                CloudRecItem x = cloudItems[0];
                string when = x.AvgSeconds >= 0
                    ? Lang.S("平均 " + BuddyData.FormatSec((long)Math.Round(x.AvgSeconds)) + " 接入", "avg " + BuddyData.FormatSec((long)Math.Round(x.AvgSeconds)))
                    : "";
                lblTip.Text = Lang.S("云端最多人接的是《" + x.Title + "》（" + x.DjCount + " 位 DJ" +
                    (when.Length > 0 ? "，" + when : "") + "）。",
                    "Most DJs mix into “" + x.Title + "” (" + x.DjCount + " DJs" +
                    (when.Length > 0 ? ", " + when : "") + ").");
                return;
            }
            lblTip.Text = Lang.S("这首歌暂时没有其他 DJ 的云端接歌记录。", "No global transitions for this track yet.");
        }

        // ---------- search ----------
        private void ShowSearchPanel()
        {
            searchActive = true;
            if (searchPanel.Visible) { txtSearch.Focus(); return; }
            searchPanel.Visible = true;
            searchPanel.BringToFront();
            content.Visible = false;
            txtSearch.Text = lastQuery;
            UpdateSearch();
            txtSearch.Focus();
            txtSearch.SelectAll();
        }

        private void CloseSearchPanel()
        {
            searchActive = false;
            searchPanel.Visible = false;
            content.Visible = true;
        }

        private void UpdateSearch()
        {
            searchResults = data.Search(txtSearch.Text, searchVisibleRows);
            hoverSearch = -1;
            searchPanel.Invalidate();
        }

        private void SearchKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                if (searchResults.Count > 0)
                {
                    lastQuery = txtSearch.Text;
                    SelectTrack(searchResults[0].Id);
                }
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                CloseSearchPanel();
            }
        }

        private void SelectTrack(long id)
        {
            Track t;
            if (!data.ById.TryGetValue(id, out t)) return;
            selected = t;
            occIndex = -1;
            page = 0;
            UpdateHeaderMode();
            UpdateNowPlaying();
            LoadCover();
            CloseSearchPanel();
            contentOffset = 8F;
            StartAnim();
            RefreshList();
        }

        private void GoLive()
        {
            selected = null;
            occIndex = -1;
            page = 0;
            UpdateHeaderMode();
            UpdateNowPlaying();
            LoadCover();
            contentOffset = 8F;
            StartAnim();
            RefreshList();
        }

        // ---------- tabs ----------
        private void TabsPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            int x = 2;
            int gap = Lang.En ? 3 : 5;
            for (int i = 0; i < tabNames.Length; i++)
            {
                Font f = (tabIndex == i) ? fTabBold : fTab;
                Size sz = TextRenderer.MeasureText(g, tabNames[i], f);
                tabRects[i] = new Rectangle(x, 5, sz.Width, 24);
                Color c = (tabIndex == i) ? TextMain : TabInactive;
                TextRenderer.DrawText(g, tabNames[i], f, new Point(x, 8), c);
                x += sz.Width + gap;
            }
            if (ulX < 0 || ulW <= 0)
            {
                ulX = tabRects[tabIndex].X;
                ulW = tabRects[tabIndex].Width;
            }
            using (SolidBrush b = new SolidBrush(Accent))
                g.FillRectangle(b, ulX, 29, ulW, 2);
        }

        private void TabsClick(object sender, MouseEventArgs e)
        {
            for (int i = 0; i < tabNames.Length; i++)
            {
                if (tabRects[i].Contains(e.Location))
                {
                    if (searchActive) CloseSearchPanel();
                    if (tabIndex != i)
                    {
                        tabIndex = i;
                        page = 0;
                        occIndex = -1;
                        contentOffset = 8F;
                        RefreshList();
                        tabs.Invalidate();
                        StartAnim();
                        UpdateTabTools();
                    }
                    return;
                }
            }
        }

        // ---------- cover / content painting ----------
        private void CoverPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (coverBmp != null)
            {
                using (GraphicsPath gp = RoundedPath(new RectangleF(0, 0, cover.Width, cover.Height), 14F))
                {
                    g.SetClip(gp, CombineMode.Replace);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(coverBmp, 0, 0, cover.Width, cover.Height);
                    g.ResetClip();
                }
                return;
            }
            RectangleF r = new RectangleF(0.5F, 0.5F, cover.Width - 1.5F, cover.Height - 1.5F);
            using (GraphicsPath gp = RoundedPath(r, 14F))
            using (LinearGradientBrush lg = new LinearGradientBrush(new RectangleF(0, 0, cover.Width, cover.Height),
                       PlaceholderA, PlaceholderB, 45F))
                g.FillPath(lg, gp);
            TextRenderer.DrawText(g, "♪", fNote, new Rectangle(0, 0, cover.Width, cover.Height),
                CoverNoteColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private void ContentPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.TranslateTransform(0, contentOffset);
            if (tabIndex == 0) DrawOccurrenceView(g);
            else DrawRecView(g);
            g.ResetTransform();
        }

        private void DrawCentered(Graphics g, string text, Rectangle rect, Font font, Color color)
        {
            TextRenderer.DrawText(g, text, font, rect, color,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }

        private void DrawRecView(Graphics g)
        {
            for (int i = 0; i < rowRects.Length; i++) rowRects[i] = Rectangle.Empty;
            if (recs.Count == 0)
            {
                DrawCentered(g, emptyText, new Rectangle(10, 10, content.Width - 20, content.Height - 20), fTip, TextSub);
                return;
            }
            for (int i = 0; i < recs.Count && i < rowRects.Length; i++)
            {
                Rectangle rc = new Rectangle(0, i * RowH + 2, content.Width, RowCardH);
                rowRects[i] = rc;
                DrawTrackCard(g, rc, recs[i].Track, recs[i].Sub, hoverRow == i, false, null);
            }
        }

        private void DrawOccurrenceView(Graphics g)
        {
            for (int i = 0; i < rowRects.Length; i++) rowRects[i] = Rectangle.Empty;
            occEarlierRect = Rectangle.Empty;
            occLaterRect = Rectangle.Empty;
            occPrevCard = Rectangle.Empty;
            occNextCard = Rectangle.Empty;
            if (occList.Count == 0 || occIndex < 0 || occIndex >= occList.Count)
            {
                DrawCentered(g, emptyText, new Rectangle(10, 10, content.Width - 20, content.Height - 20), fTip, TextSub);
                return;
            }
            Occurrence o = occList[occIndex];
            string dt = DateTimeOffset.FromUnixTimeSeconds(o.TimeUnix).LocalDateTime.ToString("yyyy.MM.dd HH:mm");
            TextRenderer.DrawText(g, dt, fBigLabel, new Point(8, 8), TextMain, TextFormatFlags.NoPrefix);

            occEarlierRect = new Rectangle(content.Width - 184, 4, 88, 26);
            occLaterRect = new Rectangle(content.Width - 92, 4, 88, 26);
            DrawPill(g, occEarlierRect, Lang.S("‹ 更早一次", "‹ Earlier"), occIndex > 0);
            DrawPill(g, occLaterRect, Lang.S("更晚一次 ›", "Later ›"), occIndex < occList.Count - 1);

            occPrevCard = new Rectangle(0, 40, content.Width, 78);
            occNextCard = new Rectangle(0, 124, content.Width, 78);
            DrawOccRow(g, occPrevCard, Lang.S("上一首", "Prev"), o.PrevId, hoverOcc == 1, Lang.S("（无记录）", "(no record)"));
            DrawOccRow(g, occNextCard, Lang.S("下一首", "Next"), o.NextId, hoverOcc == 2, Lang.S("（还没有下一首）", "(no next track yet)"));
        }

        private void DrawPill(Graphics g, Rectangle r, string text, bool enabled)
        {
            using (GraphicsPath gp = RoundedPath(r, 13F))
            using (SolidBrush b = new SolidBrush(CardBg))
                g.FillPath(b, gp);
            Color c = enabled ? TextMain : TabInactive;
            TextRenderer.DrawText(g, text, fSub, r, c, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        private void DrawOccRow(Graphics g, Rectangle rc, string label, long trackId, bool hover, string noneText)
        {
            Track t = null;
            if (trackId > 0) data.ById.TryGetValue(trackId, out t);
            if (t == null)
            {
                using (GraphicsPath gp = RoundedPath(rc, 12F))
                using (SolidBrush b = new SolidBrush(CardBg))
                    g.FillPath(b, gp);
                TextRenderer.DrawText(g, label, fBigLabel, new Rectangle(rc.X + 14, rc.Y, 52, rc.Height), TextSub,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, noneText, fSub, new Rectangle(rc.X + 78, rc.Y, rc.Width - 92, rc.Height), TabInactive,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                return;
            }
            DrawTrackCard(g, rc, t, "", hover, true, label);
        }

        private void DrawTrackCard(Graphics g, Rectangle r, Track t, string sub, bool hover, bool withLabel, string label)
        {
            using (GraphicsPath gp = RoundedPath(r, 12F))
            using (SolidBrush b = new SolidBrush(hover ? CardHover : CardBg))
                g.FillPath(b, gp);

            int iconX;
            if (withLabel)
            {
                TextRenderer.DrawText(g, label, fBigLabel, new Rectangle(r.X + 14, r.Y, 52, r.Height), TextSub,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                iconX = r.X + 72;
            }
            else iconX = r.X + 10;

            int iconSize = 40;
            Rectangle icon = new Rectangle(iconX, r.Y + (r.Height - iconSize) / 2, iconSize, iconSize);
            Bitmap th = GetThumb(t);
            if (th != null)
            {
                using (GraphicsPath gp = RoundedPath(icon, 10F))
                {
                    g.SetClip(gp, CombineMode.Replace);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(th, icon);
                    g.ResetClip();
                }
            }
            else
            {
                using (GraphicsPath gp = RoundedPath(icon, 10F))
                using (SolidBrush b = new SolidBrush(IconBg))
                    g.FillPath(b, gp);
                TextRenderer.DrawText(g, "♪", fNote, icon, IconNote,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }

            int textX = iconX + iconSize + 8;
            int rightW = 122;
            int rightX = r.Right - rightW - 12;
            int titleW = rightX - textX - 8;
            if (titleW < 30) titleW = 30;

            int top = r.Y + (r.Height - 50) / 2;
            if (top < r.Y + 2) top = r.Y + 2;
            TextRenderer.DrawText(g, t.Name, fRowTitle, new Rectangle(textX, top, titleW, 26), TextMain,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, t.Artist, fRowArtist, new Rectangle(textX, top + 27, titleW, 20), TextSub,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            string rightTop = string.Format("{0:0.#} BPM · {1}", t.Bpm, string.IsNullOrEmpty(t.Camelot) ? t.Key : t.Camelot);
            TextRenderer.DrawText(g, rightTop, fRowRight, new Rectangle(rightX, top, rightW, 26), TextMain,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (!string.IsNullOrEmpty(sub))
                TextRenderer.DrawText(g, sub, fRowSub, new Rectangle(rightX - 24, top + 27, rightW + 24, 20), TextMain,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        // ---------- content mouse ----------
        private int HitRow(Point p)
        {
            if (tabIndex == 0) return -1;
            for (int i = 0; i < recs.Count && i < rowRects.Length; i++)
                if (!rowRects[i].IsEmpty && rowRects[i].Contains(p)) return i;
            return -1;
        }

        private Track TrackAt(Point p)
        {
            if (tabIndex == 0)
            {
                if (occList.Count == 0 || occIndex < 0) return null;
                Occurrence o = occList[occIndex];
                if (!occPrevCard.IsEmpty && occPrevCard.Contains(p) && o.PrevId > 0)
                {
                    Track t; if (data.ById.TryGetValue(o.PrevId, out t)) return t;
                }
                if (!occNextCard.IsEmpty && occNextCard.Contains(p) && o.NextId > 0)
                {
                    Track t; if (data.ById.TryGetValue(o.NextId, out t)) return t;
                }
                return null;
            }
            int i = HitRow(p);
            if (i >= 0 && i < recs.Count) return recs[i].Track;
            return null;
        }

        private void ContentMouseMove(object sender, MouseEventArgs e)
        {
            if (tabIndex == 0)
            {
                int ho = 0;
                if (!occPrevCard.IsEmpty && occPrevCard.Contains(e.Location)) ho = 1;
                else if (!occNextCard.IsEmpty && occNextCard.Contains(e.Location)) ho = 2;
                if (ho != hoverOcc) { hoverOcc = ho; content.Invalidate(); }
                return;
            }
            int idx = HitRow(e.Location);
            if (idx != hoverRow) { hoverRow = idx; content.Invalidate(); }
        }

        private void ContentMouseLeave(object sender, EventArgs e)
        {
            if (hoverRow != -1 || hoverOcc != 0) { hoverRow = -1; hoverOcc = 0; content.Invalidate(); }
        }

        private void ContentMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                Track t = TrackAt(e.Location);
                if (t != null && t.Id > 0)
                {
                    menuTrackId = t.Id;
                    styleMenu.Show(content, e.Location);
                }
            }
        }

        private void ContentMouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || tabIndex != 0) return;
            if (!occEarlierRect.IsEmpty && occEarlierRect.Contains(e.Location))
            {
                if (occIndex > 0) { occIndex--; content.Invalidate(); }
                return;
            }
            if (!occLaterRect.IsEmpty && occLaterRect.Contains(e.Location))
            {
                if (occIndex < occList.Count - 1) { occIndex++; content.Invalidate(); }
                return;
            }
            if (occList.Count == 0 || occIndex < 0) return;
            Occurrence o = occList[occIndex];
            if (!occPrevCard.IsEmpty && occPrevCard.Contains(e.Location) && o.PrevId > 0) { SelectTrack(o.PrevId); return; }
            if (!occNextCard.IsEmpty && occNextCard.Contains(e.Location) && o.NextId > 0) { SelectTrack(o.NextId); return; }
        }

        private void ContentMouseDoubleClick(object sender, MouseEventArgs e)
        {
            Track t = TrackAt(e.Location);
            if (t == null) return;
            string text = string.IsNullOrEmpty(t.Artist) ? t.Name : t.Artist + " - " + t.Name;
            try
            {
                Clipboard.SetText(text);
                lblFooter.Text = Lang.S("已复制：", "Copied: ") + text;
            }
            catch { }
        }

        // ---------- search mouse / paint ----------
        private void SearchPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            TextRenderer.DrawText(g, Lang.S("查歌 · 输入歌名或歌手，回车选择第一首", "Search · title or artist, Enter picks the first result"), fSub, new Point(10, 4), TextSub, TextFormatFlags.NoPrefix);
            for (int i = 0; i < searchRects.Length; i++) searchRects[i] = Rectangle.Empty;
            for (int i = 0; i < searchResults.Count && i < searchRects.Length; i++)
            {
                Rectangle rc = new Rectangle(0, 60 + i * SearchRowH, searchPanel.Width, SearchRowH - 4);
                searchRects[i] = rc;
                DrawTrackCard(g, rc, searchResults[i], "", hoverSearch == i, false, null);
            }
            if (searchResults.Count == 0)
            {
                string msg = (txtSearch.Text == null || txtSearch.Text.Trim().Length == 0) ? Lang.S("输入关键字开始搜索", "Type a keyword to search") : Lang.S("没有找到匹配的歌曲", "No matching tracks");
                DrawCentered(g, msg, new Rectangle(0, 60, searchPanel.Width, searchPanel.Height - 60), fTip, TextSub);
            }
        }

        private void SearchMouseMove(object sender, MouseEventArgs e)
        {
            int idx = -1;
            for (int i = 0; i < searchResults.Count && i < searchRects.Length; i++)
                if (!searchRects[i].IsEmpty && searchRects[i].Contains(e.Location)) { idx = i; break; }
            if (idx != hoverSearch) { hoverSearch = idx; searchPanel.Invalidate(); }
        }

        private void SearchClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            for (int i = 0; i < searchResults.Count && i < searchRects.Length; i++)
            {
                if (!searchRects[i].IsEmpty && searchRects[i].Contains(e.Location))
                {
                    lastQuery = txtSearch.Text;
                    SelectTrack(searchResults[i].Id);
                    return;
                }
            }
        }

        public static GraphicsPath RoundedPath(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2;
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    class SettingsForm : Form
    {
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private readonly BuddyData data;
        private readonly Action<bool> onTheme;
        private readonly Action<bool> onLanguage;
        private UiHero hero;
        private UiCard cardLibrary, cardAppearance, cardStorage;
        private UiSegmented segSource, segTheme, segLang;
        private UiInput inputDb, inputState;
        private Label lblSource, lblDb, lblDefaultDb, lblTheme, lblLang, lblStateHint;
        private UiButton btnBrowse, btnDefault, btnOpenState, btnChangeState, btnDefaultState, btnCloud, btnAbout, btnClose;
        private bool loading;
        private bool openCloud;

        public bool OpenCloudRequested { get { return openCloud; } }

        public SettingsForm(BuddyData data, Action<bool> onTheme, Action<bool> onLanguage)
        {
            this.data = data;
            this.onTheme = onTheme;
            this.onLanguage = onLanguage;
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(580, 720);
            Font = new Font("Microsoft YaHei UI", 9.5F);
            BackColor = BuddyForm.Bg;
            ForeColor = BuddyForm.TextMain;
            DoubleBuffered = true;

            hero = new UiHero();
            hero.Location = new Point(20, 14);
            hero.Size = new Size(540, 80);
            hero.IconKind = "sliders";
            hero.Brand = "HOW 2 DJ · SETTINGS";
            Controls.Add(hero);
            hero.CloseClicked += delegate { Close(); };
            hero.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left || hero.IsCloseHit(e.Location)) return;
                ReleaseCapture();
                SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
            };

            // ---- library / active source ----
            cardLibrary = new UiCard();
            cardLibrary.Location = new Point(20, 106);
            cardLibrary.Size = new Size(540, 216);
            Controls.Add(cardLibrary);

            segSource = new UiSegmented();
            segSource.Location = new Point(22, 58);
            segSource.Size = new Size(280, 36);
            segSource.SelectedIndexChanged += delegate
            {
                if (loading) return;
                string mode = "auto";
                if (segSource.SelectedIndex == 1) mode = "serato";
                else if (segSource.SelectedIndex == 2) mode = "rekordbox";
                data.SetSourceMode(mode);
                inputDb.Text = data.DbPath;
                RefreshText();
            };
            cardLibrary.Controls.Add(segSource);

            lblSource = MakeLabel(cardLibrary, "", 316, 58, 200, 36, 8.75F);
            lblSource.TextAlign = ContentAlignment.MiddleRight;
            lblSource.AutoEllipsis = true;

            lblDb = MakeLabel(cardLibrary, "", 24, 101, 492, 18, 8.5F);
            inputDb = new UiInput();
            inputDb.Location = new Point(22, 120);
            inputDb.Size = new Size(496, 32);
            inputDb.Inner.ReadOnly = true;
            inputDb.Inner.TabStop = false;
            inputDb.Inner.Font = new Font("Microsoft YaHei UI", 8.25F);
            cardLibrary.Controls.Add(inputDb);

            lblDefaultDb = MakeLabel(cardLibrary, "", 24, 156, 492, 17, 8F);
            lblDefaultDb.AutoEllipsis = true;

            btnBrowse = MakeButton(cardLibrary, "", 22, 177, 106, 32);
            btnBrowse.Click += delegate
            {
                using (OpenFileDialog d = new OpenFileDialog())
                {
                    string fileName = data.IsRekordbox ? "master.db" : "master.sqlite";
                    d.Title = Lang.S("选择 " + data.SourceName + " 曲库文件（" + fileName + "）",
                        "Select the " + data.SourceName + " library file (" + fileName + ")");
                    if (data.IsRekordbox)
                        d.Filter = Lang.S("Rekordbox 曲库 (master.db)|master.db|SQLite 数据库 (*.db)|*.db|所有文件 (*.*)|*.*",
                            "Rekordbox library (master.db)|master.db|SQLite database (*.db)|*.db|All files (*.*)|*.*");
                    else
                        d.Filter = Lang.S("Serato 曲库 (master.sqlite)|master.sqlite|SQLite 数据库 (*.sqlite)|*.sqlite|所有文件 (*.*)|*.*",
                            "Serato library (master.sqlite)|master.sqlite|SQLite database (*.sqlite)|*.sqlite|All files (*.*)|*.*");
                    try { d.InitialDirectory = Path.GetDirectoryName(data.DbPath); } catch { }
                    if (d.ShowDialog(this) == DialogResult.OK)
                    {
                        data.SetDbPath(d.FileName);
                        inputDb.Text = data.DbPath;
                    }
                }
            };
            btnDefault = MakeButton(cardLibrary, "", 140, 177, 132, 32);
            btnDefault.Click += delegate
            {
                data.SetDbPath(data.DefaultDbPath);
                inputDb.Text = data.DbPath;
            };

            // ---- appearance ----
            cardAppearance = new UiCard();
            cardAppearance.Location = new Point(20, 332);
            cardAppearance.Size = new Size(540, 128);
            Controls.Add(cardAppearance);

            lblTheme = MakeLabel(cardAppearance, "", 24, 58, 240, 17, 8.5F);
            segTheme = new UiSegmented();
            segTheme.Location = new Point(22, 76);
            segTheme.Size = new Size(244, 36);
            segTheme.SelectedIndexChanged += delegate
            {
                if (loading) return;
                if (onTheme != null) onTheme(segTheme.SelectedIndex == 1);
                RefreshTheme();
            };
            cardAppearance.Controls.Add(segTheme);

            lblLang = MakeLabel(cardAppearance, "", 294, 58, 220, 17, 8.5F);
            segLang = new UiSegmented();
            segLang.Location = new Point(292, 76);
            segLang.Size = new Size(224, 36);
            segLang.SelectedIndexChanged += delegate
            {
                if (loading) return;
                bool en = segLang.SelectedIndex == 1;
                if (onLanguage != null) onLanguage(en);
                RefreshText();
            };
            cardAppearance.Controls.Add(segLang);

            // ---- local storage ----
            cardStorage = new UiCard();
            cardStorage.Location = new Point(20, 470);
            cardStorage.Size = new Size(540, 168);
            Controls.Add(cardStorage);

            inputState = new UiInput();
            inputState.Location = new Point(22, 60);
            inputState.Size = new Size(496, 32);
            inputState.Inner.ReadOnly = true;
            inputState.Inner.TabStop = false;
            inputState.Inner.Font = new Font("Microsoft YaHei UI", 8.25F);
            cardStorage.Controls.Add(inputState);

            lblStateHint = MakeLabel(cardStorage, "", 24, 97, 492, 17, 8F);
            lblStateHint.AutoEllipsis = true;

            btnOpenState = MakeButton(cardStorage, "", 22, 121, 138, 32);
            btnOpenState.Click += delegate
            {
                try
                {
                    if (File.Exists(data.StatePath))
                        Process.Start("explorer.exe", "/select,\"" + data.StatePath + "\"");
                    else
                        Process.Start("explorer.exe", "\"" + Path.GetDirectoryName(data.StatePath) + "\"");
                }
                catch { }
            };
            btnChangeState = MakeButton(cardStorage, "", 170, 121, 112, 32);
            btnChangeState.Click += delegate
            {
                using (FolderBrowserDialog d = new FolderBrowserDialog())
                {
                    d.Description = Lang.S("选择接歌历史数据（state.json）存放的文件夹", "Choose a folder for the mix history data (state.json)");
                    d.ShowNewFolderButton = true;
                    try { d.SelectedPath = Path.GetDirectoryName(data.StatePath); } catch { }
                    if (d.ShowDialog(this) == DialogResult.OK)
                    {
                        data.SetDataDir(d.SelectedPath);
                        inputState.Text = data.StatePath;
                    }
                }
            };
            btnDefaultState = MakeButton(cardStorage, "", 292, 121, 132, 32);
            btnDefaultState.Click += delegate
            {
                data.SetDataDir(null);
                inputState.Text = data.StatePath;
            };

            // ---- footer actions ----
            btnAbout = MakeButton(this, "", 20, 670, 174, 36);
            btnAbout.Click += delegate
            {
                using (AboutForm af = new AboutForm()) af.ShowDialog(this);
            };
            btnCloud = MakeButton(this, "", 204, 670, 174, 36);
            btnCloud.Tag = "primary";
            btnCloud.Click += delegate
            {
                openCloud = true;
                Close();
            };
            btnClose = MakeButton(this, "", 456, 670, 104, 36);
            btnClose.Tag = "ghost";
            btnClose.Click += delegate { Close(); };
            AcceptButton = btnClose;
            CancelButton = btnClose;

            loading = true;
            if (data.LightTheme) segTheme.SelectedIndex = 1; else segTheme.SelectedIndex = 0;
            segLang.SelectedIndex = Lang.En ? 1 : 0;
            loading = false;
            inputDb.Text = data.DbPath;
            inputState.Text = data.StatePath;

            RefreshText();
            RefreshTheme();
            Shown += delegate { UpdateWindowRegion(); };
            Paint += delegate(object s, PaintEventArgs pe)
            {
                pe.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath gp = UiTheme.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 18f))
                using (Pen p = new Pen(BuddyForm.Sep1Color, 1f)) pe.Graphics.DrawPath(p, gp);
            };
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000;
                return cp;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateWindowRegion();
        }

        private void UpdateWindowRegion()
        {
            if (Width <= 0 || Height <= 0) return;
            try
            {
                using (GraphicsPath gp = UiTheme.RoundRect(new RectangleF(0f, 0f, Width, Height), 18f)) Region = new Region(gp);
            }
            catch { }
        }

        private Label MakeLabel(Control parent, string text, int x, int y, int w, int h, float size)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(x, y);
            l.Size = new Size(w, h);
            l.AutoSize = false;
            l.AutoEllipsis = false;
            l.Font = new Font("Microsoft YaHei UI", size);
            parent.Controls.Add(l);
            return l;
        }

        private UiButton MakeButton(Control parent, string text, int x, int y, int w, int h)
        {
            UiButton b = new UiButton();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, h);
            b.TabStop = false;
            parent.Controls.Add(b);
            return b;
        }

        private void RefreshText()
        {
            Text = Lang.S("设置", "Settings");
            hero.Title = Lang.S("偏好设置", "Preferences");
            hero.Subtitle = Lang.S("数据源、外观与本地数据 · 更改会立即生效", "Source, appearance and local data · Changes apply instantly");
            cardLibrary.Title = Lang.S("曲库与数据源", "Library & data source");
            cardAppearance.Title = Lang.S("外观与语言", "Appearance & language");
            cardStorage.Title = Lang.S("本地数据存储", "Local data storage");

            bool oldLoading = loading;
            loading = true;
            segSource.Items = new string[] { Lang.S("自动检测", "Auto"), "Serato", "Rekordbox" };
            int sourceIndex = data.SourceMode == "serato" ? 1 : (data.SourceMode == "rekordbox" ? 2 : 0);
            segSource.SelectedIndex = sourceIndex;
            loading = oldLoading;
            lblSource.Text = Lang.S("当前使用：" + data.SourceName, "Active: " + data.SourceName);
            lblDb.Text = Lang.S(data.SourceName + " 曲库位置", data.SourceName + " library location");
            lblDefaultDb.Text = Lang.S("默认位置：", "Default: ") + data.DefaultDbPath;
            btnBrowse.Text = Lang.S("更改…", "Change…");
            btnDefault.Text = Lang.S("恢复默认", "Restore default");

            lblTheme.Text = Lang.S("界面主题", "Theme");
            lblLang.Text = Lang.S("语言 / Language", "Language");
            loading = true;
            segTheme.Items = new string[] { Lang.S("暗色", "Dark"), Lang.S("亮色（奶油纸）", "Light (cream)") };
            segTheme.SelectedIndex = data.LightTheme ? 1 : 0;
            segLang.Items = new string[] { "中文", "English" };
            segLang.SelectedIndex = Lang.En ? 1 : 0;
            loading = false;

            lblStateHint.Text = Lang.S("接歌记忆、曲风修改、窗口设置和 Set 都保存在这个 state.json 里",
                "Mix memory, style overrides, window settings and sets are stored in this state.json");
            btnOpenState.Text = Lang.S("打开所在文件夹", "Open folder");
            btnChangeState.Text = Lang.S("更改位置…", "Change…");
            btnDefaultState.Text = Lang.S("恢复默认", "Restore default");
            btnAbout.Text = Lang.S("关于 HOW 2 DJ", "About HOW 2 DJ");
            btnCloud.Text = Lang.S("云端账号…", "Cloud account…");
            btnClose.Text = Lang.S("关闭", "Close");
            hero.Invalidate();
            cardLibrary.Invalidate(); cardAppearance.Invalidate(); cardStorage.Invalidate();
            Invalidate(true);
        }

        private void RefreshTheme()
        {
            BackColor = BuddyForm.Bg;
            ForeColor = BuddyForm.TextMain;
            hero.BackColor = BuddyForm.Bg;
            hero.Invalidate();
            cardLibrary.ApplyTheme();
            cardAppearance.ApplyTheme();
            cardStorage.ApplyTheme();
            segSource.ApplyTheme();
            segTheme.ApplyTheme();
            segLang.ApplyTheme();
            inputDb.ApplyTheme();
            inputState.ApplyTheme();
            Label[] labels = { lblSource, lblDb, lblDefaultDb, lblTheme, lblLang, lblStateHint };
            foreach (Label l in labels)
            {
                l.BackColor = BuddyForm.CardBg;
                l.ForeColor = BuddyForm.TextSub;
            }
            UiButton[] buttons = { btnBrowse, btnDefault, btnOpenState, btnChangeState, btnDefaultState, btnCloud, btnAbout, btnClose };
            foreach (UiButton b in buttons)
            {
                string tag = b.Tag as string;
                b.ApplyTheme(tag == "primary", tag == "ghost");
            }
            Invalidate(true);
        }
    }

    class AboutForm : Form
    {
        private readonly Bitmap avatarImage;

        public AboutForm()
        {
            Text = Lang.S("关于 HOW 2 DJ", "About HOW 2 DJ");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(360, 410);
            Font = new Font("Microsoft YaHei UI", 9.5F);
            BackColor = BuddyForm.Bg;
            ForeColor = BuddyForm.TextMain;

            try
            {
                using (Stream s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("penguin.jpg"))
                {
                    if (s != null) avatarImage = new Bitmap(s);
                }
            }
            catch { }

            Panel avatar = new Panel();
            avatar.Location = new Point(125, 26);
            avatar.Size = new Size(110, 110);
            avatar.BackColor = BuddyForm.Bg;
            avatar.Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath gp = new GraphicsPath())
                {
                    gp.AddEllipse(0.5F, 0.5F, 109F, 109F);
                    e.Graphics.SetClip(gp);
                    if (avatarImage != null) e.Graphics.DrawImage(avatarImage, 0, 0, 110, 110);
                }
            };
            Controls.Add(avatar);

            Label t = new Label();
            t.Text = "HOW 2 DJ";
            t.Font = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold);
            t.ForeColor = BuddyForm.TextMain;
            t.AutoSize = false;
            t.Size = new Size(320, 34);
            t.Location = new Point(20, 152);
            t.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(t);

            Label sub = new Label();
            sub.Text = Lang.S("HOW 2 DJ接歌助手", "HOW 2 DJ Companion");
            sub.Font = new Font("Microsoft YaHei UI", 9F);
            sub.ForeColor = BuddyForm.TextSub;
            sub.AutoSize = false;
            sub.Size = new Size(320, 22);
            sub.Location = new Point(20, 188);
            sub.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(sub);

            Label version = new Label();
            version.Text = Lang.S("版本 2.0", "Version 2.0");
            version.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold);
            version.ForeColor = BuddyForm.Accent;
            version.AutoSize = false;
            version.Size = new Size(320, 22);
            version.Location = new Point(20, 216);
            version.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(version);

            Label maker = new Label();
            maker.Text = "Producer: 阿伟";
            maker.Font = new Font("Microsoft YaHei UI", 10.5F);
            maker.ForeColor = BuddyForm.TextMain;
            maker.AutoSize = false;
            maker.Size = new Size(320, 26);
            maker.Location = new Point(20, 250);
            maker.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(maker);

            Label wechat = new Label();
            wechat.Text = Lang.S("WeChat：weijun8421", "WeChat: weijun8421");
            wechat.Font = new Font("Microsoft YaHei UI", 10.5F);
            wechat.ForeColor = BuddyForm.TextMain;
            wechat.AutoSize = false;
            wechat.Size = new Size(320, 26);
            wechat.Location = new Point(20, 282);
            wechat.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(wechat);

            Label email = new Label();
            email.Text = Lang.S("Email：2696469471@qq.com", "Email: 2696469471@qq.com");
            email.Font = new Font("Microsoft YaHei UI", 10.5F);
            email.ForeColor = BuddyForm.TextMain;
            email.AutoSize = false;
            email.Size = new Size(320, 26);
            email.Location = new Point(20, 312);
            email.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(email);

            Button close = new Button();
            close.Text = Lang.S("关闭", "Close");
            close.Location = new Point(135, 356);
            close.Size = new Size(90, 32);
            close.FlatStyle = FlatStyle.Flat;
            close.FlatAppearance.BorderSize = 1;
            close.FlatAppearance.BorderColor = BuddyForm.TabInactive;
            close.FlatAppearance.MouseOverBackColor = BuddyForm.CardHover;
            close.FlatAppearance.MouseDownBackColor = BuddyForm.ButtonDown;
            close.BackColor = BuddyForm.CardBg;
            close.ForeColor = BuddyForm.TextMain;
            close.DialogResult = DialogResult.OK;
            Controls.Add(close);
            AcceptButton = close;
            CancelButton = close;
        }
    }

    /// <summary>Collapsed desktop-pet window: a per-pixel-alpha layered window with an
    /// anti-aliased circular penguin (no window region, so no jagged edge or DWM rim).</summary>
    class PenguinForm : Form
    {
        private const int WS_EX_LAYERED = 0x00080000;
        private const int WS_EX_TOOLWINDOW = 0x00000080;

        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [StructLayout(LayoutKind.Sequential)]
        struct BITMAPINFOHEADER
        {
            public int biSize, biWidth, biHeight;
            public short biPlanes, biBitCount;
            public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
        }
        [StructLayout(LayoutKind.Sequential)] struct BITMAPINFO { public BITMAPINFOHEADER bmiHeader; public int bmiColors; }

        [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr hDC);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr hObject);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFO pbmi, uint usage, out IntPtr bits, IntPtr hSection, uint offset);
        [DllImport("user32.dll")] private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, IntPtr pptDst, ref SIZE psize,
            IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int flags);

        private readonly Bitmap source;
        private int alpha;
        private System.Windows.Forms.Timer fadeTimer;
        private bool dragging;
        private Point dragStartScreen;
        private Point dragStartWin;
        private ToolTip toolTip;
        public bool AllowClose;
        public event EventHandler ExpandRequested;
        public event EventHandler CloseRequested;

        public PenguinForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(92, 92);
            TopMost = true;
            Text = "HOW 2 DJ";
            try
            {
                using (Stream s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("penguin.jpg"))
                {
                    if (s != null) source = new Bitmap(s);
                }
            }
            catch { }

            MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                dragging = true;
                dragStartScreen = Cursor.Position;
                dragStartWin = Location;
            };
            MouseMove += delegate(object s, MouseEventArgs e)
            {
                if (!dragging || e.Button != MouseButtons.Left) return;
                Point p = Cursor.Position;
                int dx = p.X - dragStartScreen.X;
                int dy = p.Y - dragStartScreen.Y;
                if (Math.Abs(dx) + Math.Abs(dy) > 3)
                    Location = new Point(dragStartWin.X + dx, dragStartWin.Y + dy);
            };
            MouseUp += delegate { dragging = false; };
            DoubleClick += delegate
            {
                EventHandler h = ExpandRequested;
                if (h != null) h(this, EventArgs.Empty);
            };
            FormClosing += delegate(object s, FormClosingEventArgs e)
            {
                if (AllowClose) return;
                e.Cancel = true;
                EventHandler h = CloseRequested;
                if (h != null) h(this, EventArgs.Empty);
            };
            toolTip = new ToolTip();
            toolTip.SetToolTip(this, Lang.S("双击展开 HOW 2 DJ · 按住可拖动", "Double-click to expand · Drag to move"));
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_LAYERED | WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        public void FadeIn()
        {
            if (toolTip != null)
                toolTip.SetToolTip(this, Lang.S("双击展开 HOW 2 DJ · 按住可拖动", "Double-click to expand · Drag to move"));
            alpha = 0;
            Render();
            if (fadeTimer == null)
            {
                fadeTimer = new System.Windows.Forms.Timer();
                fadeTimer.Interval = 15;
                fadeTimer.Tick += delegate
                {
                    alpha += 45;
                    if (alpha >= 255) { alpha = 255; fadeTimer.Stop(); }
                    Render();
                };
            }
            if (!fadeTimer.Enabled) fadeTimer.Start();
        }

        private void Render()
        {
            if (source == null || !IsHandleCreated) return;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w <= 0 || h <= 0) return;
            using (Bitmap canvas = new Bitmap(w, h, PixelFormat.Format32bppPArgb))
            {
                using (Graphics g = Graphics.FromImage(canvas))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    using (GraphicsPath gp = new GraphicsPath())
                    {
                        gp.AddEllipse(new RectangleF(0.5F, 0.5F, w - 1F, h - 1F));
                        g.SetClip(gp);
                        g.DrawImage(source, new Rectangle(0, 0, w, h));
                    }
                }
                Push(canvas);
            }
        }

        private void Push(Bitmap bmp)
        {
            IntPtr screenDc = GetDC(IntPtr.Zero);
            IntPtr memDc = CreateCompatibleDC(screenDc);
            IntPtr hBmp = IntPtr.Zero;
            IntPtr old = IntPtr.Zero;
            try
            {
                BITMAPINFO bmi = new BITMAPINFO();
                bmi.bmiHeader.biSize = Marshal.SizeOf(typeof(BITMAPINFOHEADER));
                bmi.bmiHeader.biWidth = bmp.Width;
                bmi.bmiHeader.biHeight = -bmp.Height;
                bmi.bmiHeader.biPlanes = 1;
                bmi.bmiHeader.biBitCount = 32;
                bmi.bmiHeader.biCompression = 0;
                IntPtr bits;
                hBmp = CreateDIBSection(memDc, ref bmi, 0, out bits, IntPtr.Zero, 0);
                if (hBmp == IntPtr.Zero) return;

                Rectangle rc = new Rectangle(0, 0, bmp.Width, bmp.Height);
                BitmapData bd = bmp.LockBits(rc, ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
                byte[] row = new byte[bmp.Width * 4];
                for (int y = 0; y < bmp.Height; y++)
                {
                    Marshal.Copy(new IntPtr(bd.Scan0.ToInt64() + (long)y * bd.Stride), row, 0, row.Length);
                    Marshal.Copy(row, 0, new IntPtr(bits.ToInt64() + (long)y * bmp.Width * 4), row.Length);
                }
                bmp.UnlockBits(bd);

                old = SelectObject(memDc, hBmp);
                POINT ptSrc = new POINT();
                SIZE sz = new SIZE();
                sz.cx = bmp.Width;
                sz.cy = bmp.Height;
                BLENDFUNCTION blend = new BLENDFUNCTION();
                blend.BlendOp = 0;
                blend.BlendFlags = 0;
                blend.SourceConstantAlpha = (byte)alpha;
                blend.AlphaFormat = 1;
                UpdateLayeredWindow(Handle, screenDc, IntPtr.Zero, ref sz, memDc, ref ptSrc, 0, ref blend, 2);
            }
            finally
            {
                if (old != IntPtr.Zero) SelectObject(memDc, old);
                if (hBmp != IntPtr.Zero) DeleteObject(hBmp);
                DeleteDC(memDc);
                ReleaseDC(IntPtr.Zero, screenDc);
            }
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object s, System.Threading.ThreadExceptionEventArgs e)
            {
                try
                {
                    string dir = BuddyData.ResolveDataDir();
                    System.IO.File.AppendAllText(System.IO.Path.Combine(dir, "error.txt"), e.Exception.ToString() + "\r\n\r\n");
                }
                catch { }
            };
            try
            {
                Application.Run(new BuddyForm());
            }
            catch (Exception ex)
            {
                try
                {
                    string dir = BuddyData.ResolveDataDir();
                    System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "error.txt"), ex.ToString());
                }
                catch { }
            }
        }
    }
}
