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
        public static Color Bg = Color.FromArgb(13, 13, 15);
        public static Color CardBg = Color.FromArgb(26, 26, 30);
        public static Color CardHover = Color.FromArgb(38, 38, 44);
        public static Color TextMain = Color.White;
        public static Color TextSub = Color.FromArgb(160, 160, 172);
        public static Color Accent = Color.FromArgb(255, 118, 68);
        public static Color TabInactive = Color.FromArgb(135, 135, 148);
        public static Color Good = Color.FromArgb(110, 220, 150);
        public static Color Sep1Color = Color.FromArgb(32, 32, 36);
        public static Color Sep2Color = Color.FromArgb(28, 28, 32);
        public static Color PlaceholderA = Color.FromArgb(64, 46, 96);
        public static Color PlaceholderB = Color.FromArgb(24, 24, 30);
        public static Color IconBg = Color.FromArgb(38, 38, 44);
        public static Color IconNote = Color.FromArgb(190, 190, 205);
        public static Color FooterColor = Color.FromArgb(110, 110, 122);
        public static Color ButtonHover = Color.FromArgb(34, 34, 40);
        public static Color ButtonDown = Color.FromArgb(44, 44, 50);
        public static Color GripColor = Color.FromArgb(72, 72, 82);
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
                Bg = Color.FromArgb(13, 13, 15);
                CardBg = Color.FromArgb(26, 26, 30);
                CardHover = Color.FromArgb(38, 38, 44);
                TextMain = Color.White;
                TextSub = Color.FromArgb(160, 160, 172);
                Accent = Color.FromArgb(255, 118, 68);
                TabInactive = Color.FromArgb(135, 135, 148);
                Good = Color.FromArgb(110, 220, 150);
                Sep1Color = Color.FromArgb(32, 32, 36);
                Sep2Color = Color.FromArgb(28, 28, 32);
                PlaceholderA = Color.FromArgb(64, 46, 96);
                PlaceholderB = Color.FromArgb(24, 24, 30);
                IconBg = Color.FromArgb(38, 38, 44);
                IconNote = Color.FromArgb(190, 190, 205);
                FooterColor = Color.FromArgb(110, 110, 122);
                ButtonHover = Color.FromArgb(34, 34, 40);
                ButtonDown = Color.FromArgb(44, 44, 50);
                GripColor = Color.FromArgb(72, 72, 82);
                CoverNoteColor = Color.FromArgb(236, 226, 255);
            }
        }

        static readonly string[] TabNames = { "前后曲", "常接歌曲", "新歌", "下一首", "久未播放" };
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
        private int hoverRow = -1;
        private int hoverSearch = -1;
        private int hoverOcc = 0;
        private int rowsVisible = 5;
        private int searchVisibleRows = 5;
        private bool inited;
        private readonly Rectangle[] tabRects = new Rectangle[5];
        private readonly Rectangle[] rowRects = new Rectangle[16];
        private readonly Rectangle[] searchRects = new Rectangle[16];
        private Rectangle occEarlierRect, occLaterRect, occPrevCard, occNextCard;
        private float ulX = -1f, ulW = 0f, contentOffset = 0f;

        private Label lblBrand, lblStatus, lblTitle, lblArtist, lblStyle, lblBpm, lblKey, lblTip, lblFooter;
        private Panel cover, sep1, sep2, tabs, content;
        private SmoothPanel searchPanel;
        private TextBox txtSearch;
        private Button btnBack, btnSearch, btnLive, btnPin, btnSettings, btnClose, btnSameStyle, btnShuffle;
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
            fTab = new Font("Microsoft YaHei UI", 8.5F);
            fTabBold = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold);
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
            btnShuffle = MakeHeaderButton("换一组", 350, 148, 56);
            btnShuffle.Click += delegate
            {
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
            lblFooter.Text = "HOW 2 DJ · 正在读取 Serato 曲库…";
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
            btnClose.Location = new Point(W - 60, 9);
            btnSettings.Location = new Point(W - 110, 9);
            btnPin.Location = new Point(W - 160, 9);
            btnLive.Location = new Point(W - 232, 9);
            btnSearch.Location = new Point(W - 282, 9);
            lblTitle.Width = W - 242;
            lblArtist.Width = W - 242;
            lblStyle.Width = W - 242;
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
            pollTimer.Interval = 1000;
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
            btnPin.Text = TopMost ? "已置顶" : "置顶";
            btnPin.ForeColor = TopMost ? Accent : TextSub;
            if (penguin != null) penguin.TopMost = TopMost;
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
            Button[] btns = { btnBack, btnSearch, btnLive, btnPin, btnSettings, btnClose, btnSameStyle, btnShuffle };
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
            tabs.Invalidate();
            content.Invalidate();
            cover.Invalidate();
            searchPanel.Invalidate();
            Invalidate(true);
            if (save)
            {
                data.LightTheme = light;
                data.SaveState();
            }
        }

        private void OpenSettings()
        {
            using (SettingsForm sf = new SettingsForm(data, delegate(bool light) { ApplyTheme(light, true); }))
            {
                sf.ShowDialog(this);
            }
            DoPoll();
            RefreshList();
            UpdateNowPlaying();
            Invalidate(true);
        }

        private void UpdateSameStyleButton()
        {
            btnSameStyle.Text = "同曲风";
            btnSameStyle.ForeColor = sameStyle ? Accent : TextSub;
        }

        private void UpdateHeaderMode()
        {
            bool sel = selected != null;
            lblBrand.Visible = !sel;
            btnBack.Visible = sel;
            btnLive.Visible = sel;
        }

        private void BuildStyleMenu()
        {
            styleMenu = new ContextMenuStrip();
            foreach (string st in Styles.All)
            {
                string style = st;
                ToolStripMenuItem mi = new ToolStripMenuItem(st);
                mi.Click += delegate { ApplyStyle(menuTrackId, style); };
                styleMenu.Items.Add(mi);
            }
            styleMenu.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem auto = new ToolStripMenuItem("自动判断");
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
                if (snap.Error.Length > 0)
                {
                    lblTip.Text = "读取 Serato 数据失败：" + snap.Error;
                    return;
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

                lblFooter.Text = "HOW 2 DJ · 已加载 " + data.Library.Count + " 首 · 左上角双击变企鹅 · 右键改曲风";
                if (data.Library.Count == 0) lblFooter.Text = "HOW 2 DJ · 正在读取 Serato 曲库…";
            }
            catch (Exception ex)
            {
                lblTip.Text = "出错：" + ex.Message;
            }
        }

        private void UpdateNowPlaying()
        {
            Track t = BaseTrack();
            if (t == null)
            {
                lblStatus.Text = "○ 未在播放";
                lblStatus.ForeColor = TextSub;
                lblTitle.Text = "等待播放…";
                lblArtist.Text = "在 Serato 里播放一首歌后会自动显示";
                lblBpm.Text = "";
                lblKey.Text = "";
                lblStyle.Text = "";
                return;
            }
            if (selected != null)
            {
                lblStatus.Text = "◉ 所选歌曲";
                lblStatus.ForeColor = Accent;
            }
            else if (playing)
            {
                lblStatus.Text = snap.PlayingDecks > 1 ? "● 双 Deck 混音中" : "● 正在播放";
                lblStatus.ForeColor = Good;
            }
            else
            {
                lblStatus.Text = "○ 上一次播放";
                lblStatus.ForeColor = TextSub;
            }
            lblTitle.Text = t.Name;
            lblArtist.Text = t.Artist;
            lblBpm.Text = t.Bpm > 0 ? string.Format("{0:0.#} BPM", t.Bpm) : "";
            lblKey.Text = string.IsNullOrEmpty(t.Camelot) ? t.Key : t.Key + " · " + t.Camelot;
            lblStyle.Text = "曲风：" + t.Style + "（右键可改）";
        }

        private void UpdateTip()
        {
            Track b = BaseTrack();
            if (b == null)
            {
                lblTip.Text = "打开 Serato 并播放歌曲后，这里会自动显示当前歌曲、BPM/调性和接歌建议。";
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
                lblTip.Text = "上次接点：在这首歌 " + BuddyData.FormatSec((long)sec) + " 处接入了《" + name + "》。接歌点会随每次混音自动更新。";
            }
            else
            {
                lblTip.Text = "还没有接歌记录。下一次接歌时，接歌位置会自动记在这里。";
            }
        }

        private void RefreshList()
        {
            Track b = BaseTrack();
            hoverRow = -1;
            hoverOcc = 0;
            if (b == null)
            {
                recs.Clear();
                occList.Clear();
                emptyText = "正在等待 Serato 播放歌曲…";
                content.Invalidate();
                UpdateTip();
                return;
            }
            if (tabIndex == 0)
            {
                recs.Clear();
                occList = new List<Occurrence>(data.GetOccurrences(b.Id));
                if (occList.Count == 0) occIndex = -1;
                else if (occIndex < 0 || occIndex >= occList.Count) occIndex = occList.Count - 1;
                emptyText = "这首歌还没有前后曲记录，接歌后这里会自动出现";
            }
            else
            {
                occList.Clear();
                int dtab = tabIndex - 1;
                recs = data.Recommend(dtab, b, ref page, sessionPlayed, sameStyle, rowsVisible);
                if (tabIndex == 1) emptyText = "这首歌还没有接歌记录，接歌后会自动记住";
                else if (tabIndex == 2) emptyText = sameStyle ? "同曲风下暂无新歌" : "暂无新歌";
                else if (tabIndex == 3) emptyText = sameStyle ? "同曲风下没有合适的下一首，可关闭“同曲风”查看全部" : "暂无推荐";
                else emptyText = "暂无推荐";
            }
            content.Invalidate();
            UpdateTip();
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
            for (int i = 0; i < TabNames.Length; i++)
            {
                Font f = (tabIndex == i) ? fTabBold : fTab;
                Size sz = TextRenderer.MeasureText(g, TabNames[i], f);
                tabRects[i] = new Rectangle(x, 5, sz.Width, 24);
                Color c = (tabIndex == i) ? TextMain : TabInactive;
                TextRenderer.DrawText(g, TabNames[i], f, new Point(x, 8), c);
                x += sz.Width + 10;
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
            for (int i = 0; i < TabNames.Length; i++)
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
            DrawPill(g, occEarlierRect, "‹ 更早一次", occIndex > 0);
            DrawPill(g, occLaterRect, "更晚一次 ›", occIndex < occList.Count - 1);

            occPrevCard = new Rectangle(0, 40, content.Width, 78);
            occNextCard = new Rectangle(0, 124, content.Width, 78);
            DrawOccRow(g, occPrevCard, "上一首", o.PrevId, hoverOcc == 1, "（无记录）");
            DrawOccRow(g, occNextCard, "下一首", o.NextId, hoverOcc == 2, "（还没有下一首）");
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
                if (t != null)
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
                lblFooter.Text = "已复制：" + text;
            }
            catch { }
        }

        // ---------- search mouse / paint ----------
        private void SearchPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            TextRenderer.DrawText(g, "查歌 · 输入歌名或歌手，回车选择第一首", fSub, new Point(10, 4), TextSub, TextFormatFlags.NoPrefix);
            for (int i = 0; i < searchRects.Length; i++) searchRects[i] = Rectangle.Empty;
            for (int i = 0; i < searchResults.Count && i < searchRects.Length; i++)
            {
                Rectangle rc = new Rectangle(0, 60 + i * SearchRowH, searchPanel.Width, SearchRowH - 4);
                searchRects[i] = rc;
                DrawTrackCard(g, rc, searchResults[i], "", hoverSearch == i, false, null);
            }
            if (searchResults.Count == 0)
            {
                string msg = (txtSearch.Text == null || txtSearch.Text.Trim().Length == 0) ? "输入关键字开始搜索" : "没有找到匹配的歌曲";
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
        private readonly BuddyData data;
        private readonly Action<bool> onTheme;
        private Label lblTitle, lblDb, lblDbHint, lblTheme, lblState, lblStateHint;
        private TextBox txtDb, txtState;
        private RadioButton rbDark, rbLight;
        private Button btnBrowse, btnDefault, btnOpenState, btnChangeState, btnDefaultState, btnAbout, btnClose;
        private bool loading;

        public SettingsForm(BuddyData data, Action<bool> onTheme)
        {
            this.data = data;
            this.onTheme = onTheme;
            Text = "设置";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(520, 436);
            Font = new Font("Microsoft YaHei UI", 9.5F);

            int x = 20, w = 480;
            lblTitle = MakeLabel("HOW 2 DJ 设置", x, 14, 15F, true);
            lblDb = MakeLabel("Serato 曲库位置", x, 58, 10F, true);
            txtDb = new TextBox();
            txtDb.Location = new Point(x, 84);
            txtDb.Size = new Size(w, 26);
            txtDb.ReadOnly = true;
            txtDb.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(txtDb);
            lblDbHint = MakeLabel("", x, 114, 8.5F, false);
            lblDbHint.AutoSize = false;
            lblDbHint.Size = new Size(w, 18);
            lblDbHint.AutoEllipsis = true;
            btnBrowse = MakeButton("更改…", x, 140, 100, 30);
            btnDefault = MakeButton("恢复默认", x + 110, 140, 100, 30);
            btnBrowse.Click += delegate
            {
                using (OpenFileDialog d = new OpenFileDialog())
                {
                    d.Title = "选择 Serato 曲库文件（master.sqlite）";
                    d.Filter = "Serato 曲库 (master.sqlite)|master.sqlite|SQLite 数据库 (*.sqlite)|*.sqlite|所有文件 (*.*)|*.*";
                    try { d.InitialDirectory = Path.GetDirectoryName(data.DbPath); } catch { }
                    if (d.ShowDialog(this) == DialogResult.OK)
                    {
                        data.SetDbPath(d.FileName);
                        txtDb.Text = data.DbPath;
                    }
                }
            };
            btnDefault.Click += delegate
            {
                data.SetDbPath(data.DefaultDbPath);
                txtDb.Text = data.DbPath;
            };

            lblTheme = MakeLabel("界面主题", x, 190, 10F, true);
            rbDark = new RadioButton();
            rbDark.Text = "暗色";
            rbDark.AutoSize = true;
            rbDark.Location = new Point(x, 216);
            rbDark.CheckedChanged += delegate
            {
                if (loading || !rbDark.Checked) return;
                onTheme(false);
                RefreshTheme();
            };
            Controls.Add(rbDark);
            rbLight = new RadioButton();
            rbLight.Text = "亮色（奶油纸）";
            rbLight.AutoSize = true;
            rbLight.Location = new Point(x + 90, 216);
            rbLight.CheckedChanged += delegate
            {
                if (loading || !rbLight.Checked) return;
                onTheme(true);
                RefreshTheme();
            };
            Controls.Add(rbLight);

            lblState = MakeLabel("接歌历史数据", x, 262, 10F, true);
            txtState = new TextBox();
            txtState.Location = new Point(x, 288);
            txtState.Size = new Size(w, 26);
            txtState.ReadOnly = true;
            txtState.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(txtState);
            lblStateHint = MakeLabel("接歌记忆、曲风修改和窗口设置都保存在这个 state.json 里", x, 318, 8.5F, false);
            lblStateHint.AutoSize = false;
            lblStateHint.Size = new Size(w, 18);
            lblStateHint.AutoEllipsis = true;
            btnOpenState = MakeButton("打开所在文件夹", x, 342, 130, 30);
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
            btnChangeState = MakeButton("更改位置…", x + 140, 342, 100, 30);
            btnChangeState.Click += delegate
            {
                using (FolderBrowserDialog d = new FolderBrowserDialog())
                {
                    d.Description = "选择接歌历史数据（state.json）存放的文件夹";
                    d.ShowNewFolderButton = true;
                    try { d.SelectedPath = Path.GetDirectoryName(data.StatePath); } catch { }
                    if (d.ShowDialog(this) == DialogResult.OK)
                    {
                        data.SetDataDir(d.SelectedPath);
                        txtState.Text = data.StatePath;
                    }
                }
            };
            btnDefaultState = MakeButton("恢复默认", x + 250, 342, 100, 30);
            btnDefaultState.Click += delegate
            {
                data.SetDataDir(null);
                txtState.Text = data.StatePath;
            };

            btnAbout = MakeButton("关于 HOW 2 DJ", x, 388, 150, 32);
            btnAbout.Click += delegate
            {
                using (AboutForm af = new AboutForm()) af.ShowDialog(this);
            };
            btnClose = MakeButton("关闭", x + w - 96, 388, 96, 32);
            btnClose.Click += delegate { Close(); };
            AcceptButton = btnClose;
            CancelButton = btnClose;

            loading = true;
            rbLight.Checked = data.LightTheme;
            rbDark.Checked = !data.LightTheme;
            loading = false;
            txtDb.Text = data.DbPath;
            lblDbHint.Text = "默认位置：" + data.DefaultDbPath;
            txtState.Text = data.StatePath;
            RefreshTheme();
        }

        private Label MakeLabel(string text, int x, int y, float size, bool bold)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(x, y);
            l.AutoSize = true;
            l.Font = new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular);
            Controls.Add(l);
            return l;
        }

        private Button MakeButton(string text, int x, int y, int w, int h)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, h);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = BuddyForm.TabInactive;
            b.FlatAppearance.MouseOverBackColor = BuddyForm.CardHover;
            b.FlatAppearance.MouseDownBackColor = BuddyForm.ButtonDown;
            b.BackColor = BuddyForm.CardBg;
            b.ForeColor = BuddyForm.TextMain;
            b.Cursor = Cursors.Hand;
            b.TabStop = false;
            Controls.Add(b);
            return b;
        }

        private void RefreshTheme()
        {
            BackColor = BuddyForm.Bg;
            ForeColor = BuddyForm.TextMain;
            lblTitle.ForeColor = BuddyForm.TextMain;
            lblDb.ForeColor = BuddyForm.TextMain;
            lblTheme.ForeColor = BuddyForm.TextMain;
            lblState.ForeColor = BuddyForm.TextMain;
            lblDbHint.ForeColor = BuddyForm.TextSub;
            lblStateHint.ForeColor = BuddyForm.TextSub;
            txtDb.BackColor = BuddyForm.CardBg;
            txtDb.ForeColor = BuddyForm.TextMain;
            txtState.BackColor = BuddyForm.CardBg;
            txtState.ForeColor = BuddyForm.TextMain;
            rbDark.ForeColor = BuddyForm.TextMain;
            rbLight.ForeColor = BuddyForm.TextMain;
            rbDark.BackColor = BuddyForm.Bg;
            rbLight.BackColor = BuddyForm.Bg;
            Button[] btns = { btnBrowse, btnDefault, btnOpenState, btnChangeState, btnDefaultState, btnAbout, btnClose };
            foreach (Button b in btns)
            {
                b.BackColor = BuddyForm.CardBg;
                b.ForeColor = BuddyForm.TextMain;
                b.FlatAppearance.BorderColor = BuddyForm.TabInactive;
                b.FlatAppearance.MouseOverBackColor = BuddyForm.CardHover;
                b.FlatAppearance.MouseDownBackColor = BuddyForm.ButtonDown;
            }
        }
    }

    class AboutForm : Form
    {
        private readonly Bitmap avatarImage;

        public AboutForm()
        {
            Text = "关于 HOW 2 DJ";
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
            sub.Text = "HOW 2 DJ接歌助手";
            sub.Font = new Font("Microsoft YaHei UI", 9F);
            sub.ForeColor = BuddyForm.TextSub;
            sub.AutoSize = false;
            sub.Size = new Size(320, 22);
            sub.Location = new Point(20, 188);
            sub.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(sub);

            Label maker = new Label();
            maker.Text = "制作人：阿伟";
            maker.Font = new Font("Microsoft YaHei UI", 10.5F);
            maker.ForeColor = BuddyForm.TextMain;
            maker.AutoSize = false;
            maker.Size = new Size(320, 26);
            maker.Location = new Point(20, 240);
            maker.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(maker);

            Label feedback = new Label();
            feedback.Text = "问题反馈：weijun8421";
            feedback.Font = new Font("Microsoft YaHei UI", 10.5F);
            feedback.ForeColor = BuddyForm.TextMain;
            feedback.AutoSize = false;
            feedback.Size = new Size(320, 26);
            feedback.Location = new Point(20, 270);
            feedback.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(feedback);

            Button close = new Button();
            close.Text = "关闭";
            close.Location = new Point(135, 352);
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
            toolTip.SetToolTip(this, "双击展开 HOW 2 DJ · 按住可拖动");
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
