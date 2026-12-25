using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SeratoBuddy
{
    static class UiTheme
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        public static int ToColorRef(Color c)
        {
            return c.R | (c.G << 8) | (c.B << 16);
        }

        public static void ApplyTitleBar(Form form, bool dark)
        {
            if (form == null || !form.IsHandleCreated) return;
            try
            {
                int value = dark ? 1 : 0;
                // Windows 10 2004+ / Windows 11: immersive dark title bar.
                DwmSetWindowAttribute(form.Handle, 20, ref value, sizeof(int));
                // Older builds used attribute 19.
                DwmSetWindowAttribute(form.Handle, 19, ref value, sizeof(int));
                if (dark)
                {
                    // Windows 11: match the caption exactly to the app background.
                    int caption = ToColorRef(BuddyForm.Bg);
                    DwmSetWindowAttribute(form.Handle, 35, ref caption, sizeof(int));
                    int text = ToColorRef(BuddyForm.TextMain);
                    DwmSetWindowAttribute(form.Handle, 36, ref text, sizeof(int));
                }
            }
            catch { }
        }

        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (r.Width <= 0 || r.Height <= 0) return path;
            if (radius <= 0f)
            {
                path.AddRectangle(r);
                return path;
            }
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            path.AddArc(r.X, r.Y, d, d, 180f, 90f);
            path.AddArc(r.Right - d, r.Y, d, d, 270f, 90f);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0f, 90f);
            path.AddArc(r.X, r.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        public static Color Mix(Color a, Color b, float amount)
        {
            if (amount < 0f) amount = 0f;
            if (amount > 1f) amount = 1f;
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * amount),
                (int)Math.Round(a.R + (b.R - a.R) * amount),
                (int)Math.Round(a.G + (b.G - a.G) * amount),
                (int)Math.Round(a.B + (b.B - a.B) * amount));
        }
    }

    class UiCard : Panel
    {
        public string Title = "";
        public int Radius = 16;
        public bool ShowHeader = true;
        public Color FillColor = BuddyForm.CardBg;
        public Color LineColor = BuddyForm.Sep1Color;
        public Color AccentColor = BuddyForm.Accent;
        public Color TitleColor = BuddyForm.TextMain;
        private readonly Font titleFont = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold);

        public UiCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = BuddyForm.Bg;
        }

        public void ApplyTheme()
        {
            BackColor = BuddyForm.Bg;
            FillColor = BuddyForm.CardBg;
            LineColor = BuddyForm.Sep1Color;
            AccentColor = BuddyForm.Accent;
            TitleColor = BuddyForm.TextMain;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush clear = new SolidBrush(BackColor))
                g.FillRectangle(clear, ClientRectangle);

            RectangleF box = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath gp = UiTheme.RoundRect(box, Radius))
            using (SolidBrush fill = new SolidBrush(FillColor))
                g.FillPath(fill, gp);
            using (GraphicsPath gp = UiTheme.RoundRect(box, Radius))
            using (Pen line = new Pen(LineColor, 1f))
                g.DrawPath(line, gp);

            if (ShowHeader && !string.IsNullOrEmpty(Title))
            {
                using (GraphicsPath bar = UiTheme.RoundRect(new RectangleF(20f, 17f, 4f, 18f), 2f))
                using (SolidBrush ab = new SolidBrush(AccentColor))
                    g.FillPath(ab, bar);
                TextRenderer.DrawText(g, Title, titleFont, new Rectangle(32, 10, Width - 52, 32), TitleColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                using (Pen sep = new Pen(BuddyForm.Sep1Color, 1f))
                    g.DrawLine(sep, 20, 51, Width - 20, 51);
            }
            base.OnPaint(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) titleFont.Dispose();
            base.Dispose(disposing);
        }
    }

    class UiButton : Button
    {
        public bool Primary;
        public bool Ghost;
        private bool hovered;
        private bool pressed;

        public UiButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            BackColor = BuddyForm.CardHover;
            ForeColor = BuddyForm.TextMain;
            Font = new Font("Microsoft YaHei UI", 9.5F);
            Cursor = Cursors.Hand;
        }

        public void ApplyTheme(bool primary, bool ghost)
        {
            Primary = primary;
            Ghost = ghost;
            if (primary)
            {
                BackColor = BuddyForm.Accent;
                ForeColor = BuddyForm.OnAccent;
                FlatAppearance.BorderColor = BuddyForm.Accent;
                FlatAppearance.MouseOverBackColor = UiTheme.Mix(BuddyForm.Accent, Color.White, 0.09f);
                FlatAppearance.MouseDownBackColor = UiTheme.Mix(BuddyForm.Accent, Color.Black, 0.10f);
            }
            else if (ghost)
            {
                BackColor = BuddyForm.Bg;
                ForeColor = BuddyForm.TextSub;
                FlatAppearance.BorderColor = BuddyForm.Bg;
                FlatAppearance.MouseOverBackColor = BuddyForm.CardHover;
                FlatAppearance.MouseDownBackColor = BuddyForm.ButtonDown;
            }
            else
            {
                BackColor = BuddyForm.CardHover;
                ForeColor = BuddyForm.TextMain;
                FlatAppearance.BorderColor = UiTheme.Mix(BuddyForm.CardHover, BuddyForm.TextSub, 0.28f);
                FlatAppearance.MouseOverBackColor = BuddyForm.ButtonDown;
                FlatAppearance.MouseDownBackColor = UiTheme.Mix(BuddyForm.ButtonDown, Color.Black, 0.08f);
            }
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRegion();
            Invalidate();
        }

        private void UpdateRegion()
        {
            if (Width <= 0 || Height <= 0) return;
            try
            {
                using (GraphicsPath gp = UiTheme.RoundRect(new RectangleF(0f, 0f, Width, Height), 10f))
                    Region = new Region(gp);
            }
            catch { }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled) { hovered = false; pressed = false; }
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hovered = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Enabled) pressed = true;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            pressed = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color fill = BackColor;
            Color border = FlatAppearance.BorderColor;
            Color text = ForeColor;
            if (!Enabled)
            {
                if (Ghost)
                {
                    fill = BuddyForm.Bg;
                    border = BuddyForm.Bg;
                }
                else
                {
                    fill = UiTheme.Mix(BuddyForm.CardHover, BuddyForm.Bg, 0.40f);
                    border = UiTheme.Mix(BuddyForm.CardHover, BuddyForm.Bg, 0.20f);
                }
                text = UiTheme.Mix(BuddyForm.TabInactive, BuddyForm.Bg, 0.30f);
            }
            else
            {
                if (pressed) fill = FlatAppearance.MouseDownBackColor;
                else if (hovered) fill = FlatAppearance.MouseOverBackColor;
            }
            RectangleF box = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath gp = UiTheme.RoundRect(box, 10f))
            using (SolidBrush b = new SolidBrush(fill))
                g.FillPath(b, gp);
            using (GraphicsPath gp = UiTheme.RoundRect(box, 10f))
            using (Pen p = new Pen(border, 1f))
                g.DrawPath(p, gp);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    class UiInput : Control
    {
        private readonly TextBox box;
        private bool focused;
        private Color lineColor;
        private bool showReveal;
        private bool revealHover;

        public UiInput()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 32;
            TabStop = false;
            BackColor = BuddyForm.CardHover;
            box = new TextBox();
            box.BorderStyle = BorderStyle.None;
            box.BackColor = BackColor;
            box.ForeColor = BuddyForm.TextMain;
            box.Font = new Font("Microsoft YaHei UI", 10F);
            box.TabStop = true;
            box.GotFocus += delegate { focused = true; Invalidate(); };
            box.LostFocus += delegate { focused = false; Invalidate(); };
            Controls.Add(box);
            Click += delegate { box.Focus(); };
        }

        public TextBox Inner { get { return box; } }

        public override string Text
        {
            get { return box != null ? box.Text : ""; }
            set { if (box != null) box.Text = value; }
        }

        public bool UseSystemPasswordChar
        {
            get { return box.UseSystemPasswordChar; }
            set { box.UseSystemPasswordChar = value; Invalidate(); }
        }

        public bool ShowReveal
        {
            get { return showReveal; }
            set
            {
                if (showReveal == value) return;
                showReveal = value;
                if (!value)
                {
                    revealHover = false;
                    Cursor = Cursors.Default;
                }
                LayoutBox();
                Invalidate();
            }
        }

        public void ApplyTheme()
        {
            BackColor = BuddyForm.CardHover;
            box.BackColor = BackColor;
            box.ForeColor = BuddyForm.TextMain;
            lineColor = UiTheme.Mix(BackColor, BuddyForm.TextSub, 0.25f);
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRegion();
            LayoutBox();
        }

        private void UpdateRegion()
        {
            if (Width <= 0 || Height <= 0) return;
            try
            {
                using (GraphicsPath gp = UiTheme.RoundRect(new RectangleF(0f, 0f, Width, Height), 10f))
                    Region = new Region(gp);
            }
            catch { }
        }

        private void LayoutBox()
        {
            if (box == null) return;
            box.Width = Math.Max(10, Width - 24 - (showReveal ? 30 : 0));
            box.Location = new Point(12, Math.Max(2, (Height - box.Height) / 2));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath gp = UiTheme.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 10f))
            using (SolidBrush b = new SolidBrush(BackColor))
                g.FillPath(b, gp);
            using (GraphicsPath gp = UiTheme.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 10f))
            using (Pen p = new Pen(focused ? BuddyForm.Accent : lineColor, focused ? 1.5f : 1f))
                g.DrawPath(p, gp);
            base.OnPaint(e);
            if (showReveal) DrawReveal(g);
        }

        private Rectangle RevealRect()
        {
            return new Rectangle(Width - 32, 0, 32, Height);
        }

        private void DrawReveal(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color c = !Enabled
                ? UiTheme.Mix(BuddyForm.TextSub, BackColor, 0.45f)
                : (revealHover ? BuddyForm.Accent : BuddyForm.TextSub);
            float cx = Width - 16f;
            float cy = Height / 2f;
            float halfW = 7.5f;
            float halfH = 4.3f;
            using (GraphicsPath eye = new GraphicsPath())
            using (Pen p = new Pen(c, 1.5f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                eye.AddBezier(cx - halfW, cy,
                    cx - halfW * 0.45f, cy - halfH,
                    cx + halfW * 0.45f, cy - halfH,
                    cx + halfW, cy);
                eye.AddBezier(cx + halfW, cy,
                    cx + halfW * 0.45f, cy + halfH,
                    cx - halfW * 0.45f, cy + halfH,
                    cx - halfW, cy);
                g.DrawPath(p, eye);
                using (SolidBrush b = new SolidBrush(c))
                    g.FillEllipse(b, cx - 2.2f, cy - 2.2f, 4.4f, 4.4f);
                if (box.UseSystemPasswordChar)
                {
                    using (Pen slash = new Pen(c, 1.6f))
                    {
                        slash.StartCap = LineCap.Round;
                        slash.EndCap = LineCap.Round;
                        g.DrawLine(slash, cx - halfW + 0.5f, cy + halfH + 2f,
                            cx + halfW - 0.5f, cy - halfH - 2f);
                    }
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool hover = showReveal && Enabled && RevealRect().Contains(e.Location);
            if (hover != revealHover)
            {
                revealHover = hover;
                Cursor = hover ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (revealHover)
            {
                revealHover = false;
                Cursor = Cursors.Default;
                Invalidate();
            }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && showReveal && Enabled && RevealRect().Contains(e.Location))
            {
                box.UseSystemPasswordChar = !box.UseSystemPasswordChar;
                Invalidate();
                return;
            }
            base.OnMouseDown(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (box != null) box.Enabled = Enabled;
            Invalidate();
        }
    }

    // Item model used by UiListBox: a bold title, a quiet second line and an optional pill.
    class UiListItem
    {
        public string Title = "";
        public string Subtitle = "";
        public string Badge = "";
        public bool AccentBadge = true;

        public UiListItem(string title, string subtitle, string badge, bool accentBadge)
        {
            Title = title ?? "";
            Subtitle = subtitle ?? "";
            Badge = badge ?? "";
            AccentBadge = accentBadge;
        }

        public override string ToString() { return Title; }
    }

    // Owner-drawn list with rounded, softly tinted selection instead of the system blue bar.
    class UiListBox : ListBox
    {
        private readonly Font titleFont = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold);
        private readonly Font subFont = new Font("Microsoft YaHei UI", 8.25F);
        private readonly Font badgeFont = new Font("Microsoft YaHei UI", 7.5F, FontStyle.Bold);
        private int hoverIndex = -1;

        public UiListBox()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            BorderStyle = BorderStyle.None;
            IntegralHeight = false;
            ItemHeight = 58;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            UpdateStyles();
            ApplyTheme(BuddyForm.Bg);
        }

        public void ApplyTheme(Color surface)
        {
            BackColor = surface;
            ForeColor = BuddyForm.TextMain;
            hoverIndex = -1;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = IndexFromPoint(e.Location);
            if (idx != hoverIndex) { hoverIndex = idx; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverIndex != -1) { hoverIndex = -1; Invalidate(); }
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush clear = new SolidBrush(BackColor)) g.FillRectangle(clear, e.Bounds);

            UiListItem item = Items[e.Index] as UiListItem;
            string title = item != null ? item.Title : Convert.ToString(Items[e.Index]) ?? "";
            string subtitle = item != null ? item.Subtitle : "";
            string badge = item != null ? item.Badge : "";
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            bool hover = e.Index == hoverIndex && !selected;
            RectangleF box = new RectangleF(e.Bounds.X + 4, e.Bounds.Y + 2, e.Bounds.Width - 9, e.Bounds.Height - 4);
            Color tint = UiTheme.Mix(BackColor, BuddyForm.Accent, BuddyForm.TextMain.R < 100 ? 0.15f : 0.20f);

            if (selected || hover)
            {
                using (GraphicsPath gp = UiTheme.RoundRect(box, 10f))
                using (SolidBrush fill = new SolidBrush(selected ? tint : BuddyForm.CardHover))
                    g.FillPath(fill, gp);
                if (selected)
                {
                    using (GraphicsPath gp = UiTheme.RoundRect(box, 10f))
                    using (Pen line = new Pen(UiTheme.Mix(BackColor, BuddyForm.Accent, 0.38f), 1f))
                        g.DrawPath(line, gp);
                    using (GraphicsPath bar = UiTheme.RoundRect(new RectangleF(box.X + 1f, box.Y + 13f, 3f, box.Height - 26f), 1.5f))
                    using (SolidBrush ab = new SolidBrush(BuddyForm.Accent))
                        g.FillPath(ab, bar);
                }
            }

            int x = e.Bounds.X + 16;
            int right = e.Bounds.Right - 12;
            if (badge.Length > 0)
            {
                Size bs = TextRenderer.MeasureText(g, badge, badgeFont, new Size(120, 20), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                int bw = Math.Min(126, Math.Max(34, bs.Width + 16));
                Rectangle pill = new Rectangle(right - bw, e.Bounds.Y + (e.Bounds.Height - 22) / 2, bw, 22);
                Color badgeInk = item != null && !item.AccentBadge ? BuddyForm.TextSub : BuddyForm.Accent;
                using (GraphicsPath gp = UiTheme.RoundRect(new RectangleF(pill.X + 0.5f, pill.Y + 0.5f, pill.Width - 1f, pill.Height - 1f), 11f))
                using (SolidBrush fill = new SolidBrush(UiTheme.Mix(selected ? tint : BackColor, badgeInk, BuddyForm.TextMain.R < 100 ? 0.16f : 0.20f)))
                    g.FillPath(fill, gp);
                TextRenderer.DrawText(g, badge, badgeFont, pill, badgeInk,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                right = pill.X - 8;
            }

            int titleY = subtitle.Length > 0 ? e.Bounds.Y + 8 : e.Bounds.Y + (e.Bounds.Height - 22) / 2;
            Rectangle titleRect = new Rectangle(x, titleY, Math.Max(10, right - x), 22);
            TextRenderer.DrawText(g, title, titleFont, titleRect, BuddyForm.TextMain,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            if (subtitle.Length > 0)
            {
                Rectangle subRect = new Rectangle(x, e.Bounds.Y + 29, Math.Max(10, e.Bounds.Right - 12 - x), 18);
                TextRenderer.DrawText(g, subtitle, subFont, subRect, BuddyForm.TextSub,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { titleFont.Dispose(); subFont.Dispose(); badgeFont.Dispose(); }
            base.Dispose(disposing);
        }
    }

    // Segmented picker used for two/three mutually exclusive choices (theme, language, source).
    class UiSegmented : Control
    {
        private string[] items = new string[0];
        private int selectedIndex;
        private int hoverIndex = -1;
        public event EventHandler SelectedIndexChanged;

        public UiSegmented()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Height = 36;
            Font = new Font("Microsoft YaHei UI", 9F);
            Cursor = Cursors.Hand;
            TabStop = true;
            BackColor = BuddyForm.Bg;
        }

        public string[] Items
        {
            get { return items; }
            set { items = value ?? new string[0]; if (selectedIndex >= items.Length) selectedIndex = -1; Invalidate(); }
        }

        public int SelectedIndex
        {
            get { return selectedIndex; }
            set { if (value < -1 || value >= items.Length) return; if (selectedIndex == value) return; selectedIndex = value; Invalidate(); }
        }

        public void ApplyTheme() { BackColor = BuddyForm.Bg; Invalidate(); }

        private int HitIndex(Point p)
        {
            if (items.Length == 0 || p.X < 2 || p.X >= Width - 2 || p.Y < 2 || p.Y >= Height - 2) return -1;
            float inner = Width - 6f;
            int idx = (int)((p.X - 3f) / (inner / items.Length));
            return idx < 0 || idx >= items.Length ? -1 : idx;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush clear = new SolidBrush(BackColor)) g.FillRectangle(clear, ClientRectangle);
            RectangleF track = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color trackFill = BuddyForm.TextMain.R < 100 ? BuddyForm.CardBg : BuddyForm.CardBg;
            using (GraphicsPath gp = UiTheme.RoundRect(track, 10f))
            using (SolidBrush b = new SolidBrush(trackFill)) g.FillPath(b, gp);
            using (GraphicsPath gp = UiTheme.RoundRect(track, 10f))
            using (Pen p = new Pen(Focused ? UiTheme.Mix(BuddyForm.Accent, trackFill, 0.45f) : BuddyForm.Sep1Color, 1f)) g.DrawPath(p, gp);

            if (items.Length == 0) return;
            float segW = (Width - 6f) / items.Length;
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                for (int i = 0; i < items.Length; i++)
                {
                    RectangleF cell = new RectangleF(3f + i * segW, 3f, segW, Height - 6f);
                    bool sel = i == selectedIndex;
                    if (sel)
                    {
                        using (GraphicsPath gp = UiTheme.RoundRect(cell, 8f))
                        using (SolidBrush b = new SolidBrush(BuddyForm.Accent)) g.FillPath(b, gp);
                    }
                    else if (i == hoverIndex && Enabled)
                    {
                        using (GraphicsPath gp = UiTheme.RoundRect(cell, 8f))
                        using (SolidBrush b = new SolidBrush(BuddyForm.CardHover)) g.FillPath(b, gp);
                    }
                    Color ink = sel ? BuddyForm.OnAccent : (Enabled ? BuddyForm.TextSub : BuddyForm.TabInactive);
                    using (SolidBrush tb = new SolidBrush(ink))
                        g.DrawString(items[i], Font, tb, cell, sf);
                }
            }
        }

        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = HitIndex(e.Location);
            if (idx != hoverIndex) { hoverIndex = idx; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverIndex != -1) { hoverIndex = -1; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (!Enabled || e.Button != MouseButtons.Left) return;
            int idx = HitIndex(e.Location);
            if (idx >= 0 && idx != selectedIndex)
            {
                selectedIndex = idx;
                Invalidate();
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Left || keyData == Keys.Right) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!Enabled || items.Length == 0) return;
            int next = selectedIndex;
            if (e.KeyCode == Keys.Left) next = Math.Max(0, selectedIndex - 1);
            else if (e.KeyCode == Keys.Right) next = Math.Min(items.Length - 1, selectedIndex + 1);
            else return;
            e.Handled = true;
            if (next != selectedIndex)
            {
                selectedIndex = next;
                Invalidate();
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
        }
    }

    // Minimal themed checkbox with a rounded box and vector tick.
    class UiCheckBox : Control
    {
        private bool isChecked;
        public event EventHandler CheckedChanged;

        public UiCheckBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Height = 30;
            Font = new Font("Microsoft YaHei UI", 9F);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public bool Checked
        {
            get { return isChecked; }
            set { if (isChecked == value) return; isChecked = value; Invalidate(); }
        }

        public void ApplyTheme(Color surface) { BackColor = surface; Invalidate(); }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (!Enabled) return;
            isChecked = !isChecked;
            Invalidate();
            if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if (e.KeyCode == Keys.Space) OnClick(EventArgs.Empty);
        }

        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush clear = new SolidBrush(BackColor)) g.FillRectangle(clear, ClientRectangle);
            int top = (Height - 18) / 2;
            RectangleF box = new RectangleF(0.5f, top + 0.5f, 17f, 17f);
            if (isChecked)
            {
                using (GraphicsPath gp = UiTheme.RoundRect(box, 5f))
                using (SolidBrush b = new SolidBrush(Enabled ? BuddyForm.Accent : UiTheme.Mix(BuddyForm.Accent, BackColor, 0.5f))) g.FillPath(b, gp);
                using (Pen tick = new Pen(BuddyForm.OnAccent, 1.8f))
                {
                    tick.StartCap = LineCap.Round; tick.EndCap = LineCap.Round; tick.LineJoin = LineJoin.Round;
                    g.DrawLines(tick, new PointF[] { new PointF(4.2f, top + 9.2f), new PointF(7.6f, top + 12.5f), new PointF(13.3f, top + 5.8f) });
                }
            }
            else
            {
                using (GraphicsPath gp = UiTheme.RoundRect(box, 5f))
                using (SolidBrush b = new SolidBrush(UiTheme.Mix(BackColor, BuddyForm.TextSub, 0.16f))) g.FillPath(b, gp);
                using (GraphicsPath gp = UiTheme.RoundRect(box, 5f))
                using (Pen p = new Pen(UiTheme.Mix(BackColor, BuddyForm.TextSub, 0.62f), 1.4f)) g.DrawPath(p, gp);
            }
            if (Focused && ShowFocusCues)
            {
                using (GraphicsPath gp = UiTheme.RoundRect(new RectangleF(0f, top - 1f, 19f, 20f), 6f))
                using (Pen p = new Pen(UiTheme.Mix(BackColor, BuddyForm.Accent, 0.55f), 1f) { DashStyle = DashStyle.Dot })
                    g.DrawPath(p, gp);
            }
            Rectangle textRect = new Rectangle(27, 0, Math.Max(10, Width - 27), Height);
            TextRenderer.DrawText(g, Text, Font, textRect, Enabled ? BuddyForm.TextMain : BuddyForm.TabInactive,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }
    }

    // Shared orange gradient banner for secondary windows. Mirrors the CloudForm hero.
    class UiHero : Control
    {
        public string Brand = "";
        public string Title = "";
        public string Subtitle = "";
        public string Glyph = "♫";
        public string IconKind = "";
        public string ActionText = "";
        public event EventHandler CloseClicked;
        public event EventHandler ActionClicked;

        private readonly Font fBrand = new Font("Microsoft YaHei UI", 8F, FontStyle.Bold);
        private readonly Font fTitle = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold);
        private readonly Font fSub = new Font("Microsoft YaHei UI", 9F);
        private readonly Font fIcon = new Font("Segoe UI Symbol", 24F);
        private readonly Font fAction = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold);
        private bool closeHover, closeDown, actionHover, actionDown;

        public UiHero()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = BuddyForm.Bg;
            TabStop = false;
        }

        private Rectangle CloseRect { get { return new Rectangle(Width - 46, 14, 32, 32); } }
        private Rectangle ActionRect
        {
            get
            {
                if (string.IsNullOrEmpty(ActionText)) return Rectangle.Empty;
                Size sz = TextRenderer.MeasureText(ActionText, fAction, new Size(200, 30), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                int w = sz.Width + 26;
                return new Rectangle(Width - 58 - w, (Height - 30) / 2, w, 30);
            }
        }
        public bool IsCloseHit(Point p) { return CloseRect.Contains(p); }
        public bool IsActionHit(Point p) { return ActionRect.Contains(p); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush clear = new SolidBrush(BackColor)) g.FillRectangle(clear, ClientRectangle);
            RectangleF box = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color from = BuddyForm.HeroFrom;
            Color to = BuddyForm.HeroTo;
            using (GraphicsPath gp = UiTheme.RoundRect(box, 18f))
            using (LinearGradientBrush brush = new LinearGradientBrush(new RectangleF(0f, 0f, Width, Height), from, to, 22f))
                g.FillPath(brush, gp);
            using (GraphicsPath gp = UiTheme.RoundRect(box, 18f))
            {
                g.SetClip(gp);
                using (SolidBrush glow = new SolidBrush(Color.FromArgb(20, 255, 255, 255)))
                    g.FillEllipse(glow, Width - 170, -110, 330, 300);
                using (SolidBrush glow2 = new SolidBrush(Color.FromArgb(12, 255, 255, 255)))
                    g.FillEllipse(glow2, Width - 280, 34, 220, 150);
                g.ResetClip();
            }

            Rectangle icon = new Rectangle(22, 21, 48, 48);
            using (SolidBrush ib = new SolidBrush(Color.FromArgb(48, 255, 255, 255))) g.FillEllipse(ib, icon);
            using (Pen ip = new Pen(Color.FromArgb(80, 255, 255, 255), 1f)) g.DrawEllipse(ip, icon);
            if (IconKind == "sliders") DrawSlidersIcon(g, icon);
            else
                TextRenderer.DrawText(g, Glyph, fIcon, icon, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            Color brandColor = BuddyForm.HeroBrand;
            int textRight = Math.Max(150, Width - 210);
            TextRenderer.DrawText(g, Brand, fBrand, new Rectangle(86, 11, textRight, 18), brandColor,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, Title, fTitle, new Rectangle(86, 27, textRight, 29), Color.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, Subtitle, fSub, new Rectangle(86, 57, Math.Max(120, Width - 108), 22),
                BuddyForm.HeroSub, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            Rectangle ar = ActionRect;
            if (!ar.IsEmpty)
            {
                using (GraphicsPath gp = UiTheme.RoundRect(new RectangleF(ar.X + 0.5f, ar.Y + 0.5f, ar.Width - 1f, ar.Height - 1f), 15f))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(actionDown ? 70 : (actionHover ? 56 : 34), 255, 255, 255)))
                    g.FillPath(fill, gp);
                using (GraphicsPath gp = UiTheme.RoundRect(new RectangleF(ar.X + 0.5f, ar.Y + 0.5f, ar.Width - 1f, ar.Height - 1f), 15f))
                using (Pen p = new Pen(Color.FromArgb(64, 255, 255, 255), 1f)) g.DrawPath(p, gp);
                TextRenderer.DrawText(g, ActionText, fAction, ar, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            Rectangle close = CloseRect;
            if (closeHover || closeDown)
                using (SolidBrush cb = new SolidBrush(Color.FromArgb(closeDown ? 74 : 48, 255, 255, 255))) g.FillEllipse(cb, close);
            using (Pen cp = new Pen(Color.White, 2f))
            {
                cp.StartCap = LineCap.Round; cp.EndCap = LineCap.Round;
                g.DrawLine(cp, close.X + 10, close.Y + 10, close.X + 22, close.Y + 22);
                g.DrawLine(cp, close.X + 22, close.Y + 10, close.X + 10, close.Y + 22);
            }
        }

        // Crisp vector settings icon: three tuning rails with hollow knobs, instead of a font glyph.
        private static void DrawSlidersIcon(Graphics g, Rectangle icon)
        {
            float cx = icon.X + icon.Width / 2f;
            float cy = icon.Y + icon.Height / 2f;
            float[] ys = { cy - 8f, cy, cy + 8f };
            float[] knobs = { cx + 4f, cx - 4f, cx + 2f };
            using (Pen rail = new Pen(Color.FromArgb(238, 255, 255, 255), 2.2f))
            {
                rail.StartCap = LineCap.Round;
                rail.EndCap = LineCap.Round;
                for (int i = 0; i < ys.Length; i++)
                    g.DrawLine(rail, cx - 13f, ys[i], cx + 13f, ys[i]);
                using (SolidBrush hole = new SolidBrush(BuddyForm.HeroTo))
                using (Pen ring = new Pen(Color.FromArgb(245, 255, 255, 255), 2.2f))
                {
                    for (int i = 0; i < ys.Length; i++)
                    {
                        RectangleF knob = new RectangleF(knobs[i] - 3.6f, ys[i] - 3.6f, 7.2f, 7.2f);
                        g.FillEllipse(hole, knob);
                        g.DrawEllipse(ring, knob);
                    }
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool ch = CloseRect.Contains(e.Location);
            bool ah = ActionRect.Contains(e.Location);
            if (ch != closeHover || ah != actionHover)
            {
                closeHover = ch; actionHover = ah;
                Cursor = (ch || ah) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (closeHover || closeDown || actionHover || actionDown)
            {
                closeHover = closeDown = actionHover = actionDown = false;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (CloseRect.Contains(e.Location)) closeDown = true;
            else if (ActionRect.Contains(e.Location)) actionDown = true;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            bool c = closeDown && CloseRect.Contains(e.Location);
            bool a = actionDown && ActionRect.Contains(e.Location);
            closeDown = actionDown = false;
            Invalidate();
            if (c && CloseClicked != null) CloseClicked(this, EventArgs.Empty);
            else if (a && ActionClicked != null) ActionClicked(this, EventArgs.Empty);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { fBrand.Dispose(); fTitle.Dispose(); fSub.Dispose(); fIcon.Dispose(); fAction.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
