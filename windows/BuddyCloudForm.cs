using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SeratoBuddy
{
    class CloudForm : Form
    {
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private readonly BuddyData data;
        private readonly Action<bool> onTheme;
        private readonly Action<bool> onLanguage;

        private CloudHero hero;
        private UiCard cardAccount, cardSync;
        private UiInput inputEmail, inputPassword, inputConfirm;
        private Label lblEmail, lblPassword, lblConfirm, lblSyncStatus, lblInfo, lblFooter;
        private UiButton btnLogin, btnRegister, btnLogout;
        private UiButton btnUploadConfig, btnDownloadConfig, btnUploadHistory, btnClose;
        private bool infoIsError;
        private bool infoIsHint = true;
        private bool registerMode;

        public CloudForm(BuddyData data, Action<bool> onTheme, Action<bool> onLanguage)
        {
            this.data = data;
            this.onTheme = onTheme;
            this.onLanguage = onLanguage;
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(600, 616);
            Font = new Font("Microsoft YaHei UI", 9.5F);
            BackColor = BuddyForm.Bg;
            ForeColor = BuddyForm.TextMain;
            DoubleBuffered = true;

            hero = new CloudHero();
            hero.Location = new Point(20, 18);
            hero.Size = new Size(560, 100);
            Controls.Add(hero);
            hero.CloseClicked += delegate { Close(); };
            hero.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                if (hero.IsCloseHit(e.Location)) return;
                ReleaseCapture();
                SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
            };

            BuildAccountCard();
            BuildSyncCard();
            BuildFooter();

            AcceptButton = btnLogin;
            CancelButton = btnClose;

            RefreshText();
            RefreshTheme();
            inputEmail.Text = data.CloudEmail;
            inputEmail.UseSystemPasswordChar = false;
            inputPassword.UseSystemPasswordChar = true;
            inputConfirm.UseSystemPasswordChar = true;
            RefreshAccount();
            ShowHint();

            Shown += delegate
            {
                UpdateWindowRegion();
                if (!data.IsCloudLoggedIn) inputEmail.Inner.Focus();
            };
            FormClosing += delegate { data.SaveState(); };
            Paint += delegate(object s, PaintEventArgs pe)
            {
                pe.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath gp = UiTheme.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 18f))
                using (Pen p = new Pen(BuddyForm.Sep1Color, 1f))
                    pe.Graphics.DrawPath(p, gp);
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
                using (GraphicsPath gp = UiTheme.RoundRect(new RectangleF(0f, 0f, Width, Height), 18f))
                    Region = new Region(gp);
            }
            catch { }
        }

        private void BuildAccountCard()
        {
            cardAccount = new UiCard();
            cardAccount.Location = new Point(20, 132);
            cardAccount.Size = new Size(560, 228);
            Controls.Add(cardAccount);

            lblEmail = MakeLabel(cardAccount, "", 22, 58, 200, 18, 9F);
            inputEmail = new UiInput();
            inputEmail.Location = new Point(20, 76);
            inputEmail.Size = new Size(520, 32);
            cardAccount.Controls.Add(inputEmail);

            lblPassword = MakeLabel(cardAccount, "", 22, 116, 200, 18, 9F);
            inputPassword = new UiInput();
            inputPassword.Location = new Point(20, 134);
            inputPassword.Size = new Size(250, 32);
            inputPassword.ShowReveal = true;
            cardAccount.Controls.Add(inputPassword);

            lblConfirm = MakeLabel(cardAccount, "", 292, 116, 240, 18, 9F);
            inputConfirm = new UiInput();
            inputConfirm.Location = new Point(290, 134);
            inputConfirm.Size = new Size(250, 32);
            inputConfirm.ShowReveal = true;
            cardAccount.Controls.Add(inputConfirm);

            btnLogin = MakeButton(cardAccount, "", 20, 178, 140, 34);
            btnRegister = MakeButton(cardAccount, "", 170, 178, 132, 34);
            btnLogout = MakeButton(cardAccount, "", 420, 178, 120, 34);
            btnLogin.Click += delegate { if (registerMode) DoRegister(); else DoLogin(); };
            btnRegister.Click += delegate
            {
                if (data.IsCloudLoggedIn) return;
                registerMode = !registerMode;
                ClearPasswordFields();
                UpdateAuthMode();
                ShowHint();
                inputPassword.Inner.Focus();
            };
            btnLogout.Click += delegate { DoLogout(); };
        }

        private void BuildSyncCard()
        {
            cardSync = new UiCard();
            cardSync.Location = new Point(20, 374);
            cardSync.Size = new Size(560, 178);
            Controls.Add(cardSync);

            lblSyncStatus = MakeLabel(cardSync, "", 22, 58, 520, 20, 9F);
            lblSyncStatus.AutoEllipsis = true;

            btnUploadConfig = MakeButton(cardSync, "", 20, 84, 168, 34);
            btnDownloadConfig = MakeButton(cardSync, "", 196, 84, 168, 34);
            btnUploadHistory = MakeButton(cardSync, "", 372, 84, 168, 34);
            btnUploadConfig.Click += delegate { DoUploadConfig(); };
            btnDownloadConfig.Click += delegate { DoDownloadConfig(); };
            btnUploadHistory.Click += delegate { DoUploadHistory(); };

            lblInfo = MakeLabel(cardSync, "", 22, 126, 516, 40, 8.5F);
            lblInfo.UseCompatibleTextRendering = false;
            lblInfo.AutoEllipsis = false;
        }

        private void BuildFooter()
        {
            lblFooter = MakeLabel(this, "", 22, 564, 390, 34, 8.5F);
            btnClose = MakeButton(this, "", 488, 562, 92, 34);
            btnClose.Click += delegate { Close(); };
        }

        private Label MakeLabel(Control parent, string text, int x, int y, int w, int h, float size)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(x, y);
            l.Size = new Size(w, h);
            l.AutoSize = false;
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
            Text = Lang.S("HOW 2 DJ · 云端账号与同步", "HOW 2 DJ · Cloud & Sync");
            cardAccount.Title = Lang.S("云端账号", "Cloud account");
            cardSync.Title = Lang.S("配置与接歌历史", "Settings & history");
            cardAccount.Invalidate();
            cardSync.Invalidate();
            lblEmail.Text = Lang.S("邮箱", "Email");
            lblPassword.Text = Lang.S("密码", "Password");
            lblConfirm.Text = Lang.S("确认密码", "Confirm password");
            btnLogout.Text = Lang.S("退出登录", "Sign out");
            btnUploadConfig.Text = Lang.S("上传配置", "Upload settings");
            btnDownloadConfig.Text = Lang.S("下载配置", "Download settings");
            btnUploadHistory.Text = Lang.S("上传接歌历史", "Upload history");
            btnClose.Text = Lang.S("关闭", "Close");
            lblFooter.Text = Lang.S("原始接歌记录仅自己可读 · 推荐为匿名聚合",
                "Raw mix events stay private · recommendations are aggregated");
            hero.Invalidate();
            UpdateAuthMode();
            if (infoIsHint)
            {
                lblInfo.Text = HintText();
                lblInfo.ForeColor = BuddyForm.TextSub;
            }
        }

        private string HintText()
        {
            if (data.IsCloudLoggedIn)
                return Lang.S("已登录，可以开始同步配置和接歌历史。",
                    "Signed in. Use the buttons below to sync settings and history.");
            if (registerMode)
                return Lang.S("注册新账号：请再次输入密码确认；提交后需要打开邮箱中的验证链接，再回来登录。",
                    "Create account: confirm your password above. Check your inbox for the verification link, then sign in.");
            return Lang.S("输入邮箱和密码登录；第一次使用请点「注册新账号」。登录后可同步配置与接歌历史，本地功能不受影响。",
                "Enter your email and password to sign in. New here? Choose Create account. Syncing is optional.");
        }

        private void UpdateAuthMode()
        {
            bool logged = data.IsCloudLoggedIn;
            if (logged) registerMode = false;
            bool registering = registerMode && !logged;
            lblConfirm.Visible = registering;
            inputConfirm.Visible = registering;
            inputPassword.Location = new Point(20, 134);
            inputPassword.Size = registering ? new Size(250, 32) : new Size(520, 32);
            if (logged)
            {
                btnLogin.Text = Lang.S("登录", "Sign in");
                btnRegister.Text = Lang.S("注册新账号", "Create account");
            }
            else if (registering)
            {
                btnLogin.Text = Lang.S("注册", "Create account");
                btnRegister.Text = Lang.S("返回登录", "Back to sign in");
            }
            else
            {
                btnLogin.Text = Lang.S("登录", "Sign in");
                btnRegister.Text = Lang.S("注册新账号", "Create account");
            }
            btnLogin.Enabled = !logged;
            btnRegister.Enabled = !logged;
            btnLogout.Enabled = logged;
        }

        private void RefreshTheme()
        {
            BackColor = BuddyForm.Bg;
            ForeColor = BuddyForm.TextMain;
            cardAccount.ApplyTheme();
            cardSync.ApplyTheme();
            hero.BackColor = BuddyForm.Bg;
            hero.Invalidate();

            Label[] cardLabels = { lblEmail, lblPassword, lblConfirm, lblSyncStatus, lblInfo };
            foreach (Label l in cardLabels)
            {
                l.BackColor = BuddyForm.CardBg;
                l.ForeColor = BuddyForm.TextSub;
            }
            lblFooter.BackColor = BuddyForm.Bg;
            lblFooter.ForeColor = BuddyForm.TextSub;
            inputEmail.ApplyTheme();
            inputPassword.ApplyTheme();
            inputConfirm.ApplyTheme();

            btnLogin.ApplyTheme(true, false);
            btnRegister.ApplyTheme(false, false);
            btnLogout.ApplyTheme(false, false);
            btnUploadConfig.ApplyTheme(false, false);
            btnDownloadConfig.ApplyTheme(false, false);
            btnUploadHistory.ApplyTheme(true, false);
            btnClose.ApplyTheme(false, true);

            if (infoIsError) lblInfo.ForeColor = ErrorColor();
            else lblInfo.ForeColor = BuddyForm.TextSub;
            Invalidate(true);
        }

        private Color ErrorColor()
        {
            return data.LightTheme ? Color.FromArgb(176, 55, 45) : Color.FromArgb(255, 128, 112);
        }

        private void RefreshAccount()
        {
            bool logged = data.IsCloudLoggedIn;
            UpdateAuthMode();
            btnUploadConfig.Enabled = logged;
            btnDownloadConfig.Enabled = logged;
            btnUploadHistory.Enabled = logged;
            hero.LoggedIn = logged;
            hero.Email = data.CloudEmail ?? "";
            hero.Invalidate();

            if (logged)
            {
                string last = data.CloudLastSyncUnix > 0
                    ? DateTimeOffset.FromUnixTimeSeconds(data.CloudLastSyncUnix).LocalDateTime.ToString("yyyy-MM-dd HH:mm")
                    : Lang.S("尚未同步", "not synced yet");
                string cfg = data.CloudConfigUpdatedAt > 0
                    ? DateTimeOffset.FromUnixTimeSeconds(data.CloudConfigUpdatedAt).LocalDateTime.ToString("yyyy-MM-dd HH:mm")
                    : Lang.S("尚未保存", "not saved yet");
                lblSyncStatus.Text = Lang.S("配置：" + cfg + "  ·  接歌历史：" + last,
                    "Settings: " + cfg + "  ·  History: " + last);
            }
            else
            {
                lblSyncStatus.Text = Lang.S("登录后可用：配置同步与接歌历史", "Available after signing in: settings and mix history");
            }
        }

        private void ShowHint()
        {
            infoIsHint = true;
            infoIsError = false;
            lblInfo.ForeColor = BuddyForm.TextSub;
            lblInfo.Text = HintText();
        }

        private void ShowInfo(string s)
        {
            infoIsHint = false;
            infoIsError = false;
            lblInfo.ForeColor = BuddyForm.TextSub;
            lblInfo.Text = s ?? "";
        }

        private void ShowError(string s)
        {
            infoIsHint = false;
            infoIsError = true;
            lblInfo.ForeColor = ErrorColor();
            lblInfo.Text = s ?? "";
        }

        private static string NiceError(string err)
        {
            return string.IsNullOrEmpty(err) ? "未知错误" : err;
        }

        private void DoLogin()
        {
            string email = (inputEmail.Text ?? "").Trim();
            string pw = inputPassword.Text ?? "";
            if (email.Length == 0 || pw.Length == 0)
            {
                ShowError(Lang.S("请输入邮箱和密码。", "Enter email and password."));
                return;
            }
            Cursor = Cursors.WaitCursor;
            try
            {
                CloudAuthResult r = CloudClient.SignIn(email, pw);
                if (!r.Ok)
                {
                    ShowError(Lang.S("登录失败：", "Sign in failed: ") + FriendlyAuthError(r.Error));
                    return;
                }
                data.CloudStoreSession(r);
                registerMode = false;
                inputEmail.Text = data.CloudEmail;
                ClearPasswordFields();
                RefreshText();
                RefreshTheme();
                RefreshAccount();
                ShowInfo(Lang.S("登录成功，可以开始同步配置和接歌历史。", "Signed in. You can now sync settings and mix history."));
            }
            finally { Cursor = Cursors.Default; }
        }

        private void DoRegister()
        {
            string email = (inputEmail.Text ?? "").Trim();
            string pw = inputPassword.Text ?? "";
            string confirm = inputConfirm.Text ?? "";
            if (email.Length == 0 || pw.Length == 0)
            {
                ShowError(Lang.S("请输入邮箱和密码。", "Enter email and password."));
                return;
            }
            if (confirm.Length == 0)
            {
                ShowError(Lang.S("请再次输入密码。", "Re-enter the password."));
                return;
            }
            if (pw.Length < 6)
            {
                ShowError(Lang.S("密码至少 6 位。", "Password must be at least 6 characters."));
                return;
            }
            if (pw != confirm)
            {
                ShowError(Lang.S("两次输入的密码不一致。", "The passwords do not match."));
                return;
            }
            Cursor = Cursors.WaitCursor;
            try
            {
                CloudAuthResult r = CloudClient.SignUp(email, pw);
                if (!r.Ok)
                {
                    ShowError(Lang.S("注册失败：", "Sign up failed: ") + FriendlyAuthError(r.Error));
                    return;
                }
                if (r.NeedsConfirmation)
                {
                    registerMode = false;
                    ClearPasswordFields();
                    UpdateAuthMode();
                    ShowInfo(Lang.S("注册成功，请查收 " + email + " 的验证邮件，完成验证后再回来登录。",
                        "Registered. Check " + email + " for the verification link, then sign in."));
                    return;
                }
                data.CloudStoreSession(r);
                registerMode = false;
                inputEmail.Text = data.CloudEmail;
                ClearPasswordFields();
                RefreshText();
                RefreshTheme();
                RefreshAccount();
                ShowInfo(Lang.S("注册并登录成功。", "Registered and signed in."));
            }
            finally { Cursor = Cursors.Default; }
        }

        private void DoLogout()
        {
            if (!data.IsCloudLoggedIn) return;
            string keepEmail = inputEmail.Text;
            string err;
            Cursor = Cursors.WaitCursor;
            try { data.CloudLogout(out err); }
            finally { Cursor = Cursors.Default; }
            inputEmail.Text = keepEmail;
            registerMode = false;
            ClearPasswordFields();
            RefreshAccount();
            ShowInfo(Lang.S("已退出登录。本地数据和 Set 不受影响。", "Signed out. Local data and sets are unaffected."));
        }

        private void ClearPasswordFields()
        {
            inputPassword.Text = "";
            inputConfirm.Text = "";
            inputPassword.UseSystemPasswordChar = true;
            inputConfirm.UseSystemPasswordChar = true;
        }

        private static string FriendlyAuthError(string err)
        {
            if (string.IsNullOrEmpty(err)) return Lang.S("未知错误", "Unknown error");
            string e = err.ToLowerInvariant();
            if (e.IndexOf("email not confirmed") >= 0 || e.IndexOf("email_not_confirmed") >= 0)
                return Lang.S("邮箱尚未验证，请先点击验证邮件中的链接。",
                    "Email is not verified yet. Click the link in the verification email first.");
            if (e.IndexOf("invalid login credentials") >= 0 || e.IndexOf("invalid_credentials") >= 0
                || e.IndexOf("invalid_grant") >= 0)
                return Lang.S("邮箱或密码错误。", "Invalid email or password.");
            if (e.IndexOf("already registered") >= 0 || e.IndexOf("already been registered") >= 0)
                return Lang.S("该邮箱已经注册，请直接登录。", "This email is already registered. Please sign in.");
            if (e.IndexOf("password") >= 0 && (e.IndexOf("at least") >= 0 || e.IndexOf("too short") >= 0
                || e.IndexOf("weak") >= 0))
                return Lang.S("密码至少 6 位，且不能太简单。", "Password must be at least 6 characters and not too weak.");
            if ((e.IndexOf("email address") >= 0 && e.IndexOf("invalid") >= 0)
                || e.IndexOf("email_address_invalid") >= 0 || e.IndexOf("unable to validate email") >= 0)
                return Lang.S("邮箱地址无效，请使用可收信的邮箱。", "Invalid email address. Please use an address you can receive mail at.");
            if (e.IndexOf("rate limit") >= 0 || e.IndexOf("too many") >= 0)
                return Lang.S("操作太频繁，请稍后再试。", "Too many attempts. Please try again later.");
            return err;
        }

        private void DoUploadConfig()
        {
            string err;
            Cursor = Cursors.WaitCursor;
            bool ok;
            try { ok = data.CloudUploadConfig(out err); }
            finally { Cursor = Cursors.Default; }
            RefreshAccount();
            if (ok) ShowInfo(Lang.S("配置已上传。", "Settings uploaded."));
            else ShowError(Lang.S("上传失败：", "Upload failed: ") + NiceError(err));
        }

        private void DoDownloadConfig()
        {
            if (!data.IsCloudLoggedIn)
            {
                ShowHint();
                return;
            }
            if (MessageBox.Show(this,
                Lang.S("下载云端配置会覆盖本机的主题、语言、数据源和曲风修改。继续吗？",
                    "Downloading cloud settings will overwrite local theme, language, source and style overrides. Continue?"),
                Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            bool oldLight = data.LightTheme;
            string oldLang = data.Language;
            string oldSourceMode = data.SourceMode;
            string err;
            Cursor = Cursors.WaitCursor;
            bool ok;
            try { ok = data.CloudDownloadConfig(out err); }
            finally { Cursor = Cursors.Default; }
            if (!ok)
            {
                ShowError(Lang.S("下载失败：", "Download failed: ") + NiceError(err));
                return;
            }
            if (onTheme != null && data.LightTheme != oldLight) onTheme(data.LightTheme);
            if (data.Language != oldLang)
            {
                Lang.En = data.Language == "en";
                if (onLanguage != null) onLanguage(Lang.En);
            }
            RefreshText();
            RefreshTheme();
            RefreshAccount();
            string extra = data.SourceMode != oldSourceMode ? Lang.S("（数据源已切换）", " (source switched)") : "";
            ShowInfo(Lang.S("云端配置已下载并应用。", "Cloud settings downloaded and applied.") + extra);
        }

        private void DoUploadHistory()
        {
            if (!data.IsCloudLoggedIn)
            {
                ShowHint();
                return;
            }
            string err;
            int total;
            int inserted;
            Cursor = Cursors.WaitCursor;
            try { inserted = data.CloudUploadHistory(out total, out err); }
            finally { Cursor = Cursors.Default; }
            RefreshAccount();
            if (!string.IsNullOrEmpty(err))
            {
                ShowError(Lang.S("上传失败：", "Upload failed: ") + NiceError(err));
                return;
            }
            ShowInfo(Lang.S("本地接歌记录 " + total + " 条，云端新增 " + inserted + " 条。重复上传不会重复计数。",
                "Local transitions: " + total + " · newly stored: " + inserted + ". Re-uploading does not double-count."));
        }
    }

    class CloudHero : Control
    {
        public bool LoggedIn;
        public string Email = "";
        public event EventHandler CloseClicked;

        private readonly Font fBrand = new Font("Microsoft YaHei UI", 8F, FontStyle.Bold);
        private readonly Font fTitle = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold);
        private readonly Font fSub = new Font("Microsoft YaHei UI", 9F);
        private readonly Font fIcon = new Font("Segoe UI Symbol", 26F);
        private bool closeHover, closeDown;

        public CloudHero()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = BuddyForm.Bg;
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush clear = new SolidBrush(BackColor))
                g.FillRectangle(clear, ClientRectangle);

            RectangleF box = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color from = BuddyForm.HeroFrom;
            Color to = BuddyForm.HeroTo;
            using (GraphicsPath gp = UiTheme.RoundRect(box, 18f))
            using (LinearGradientBrush brush = new LinearGradientBrush(
                new RectangleF(0f, 0f, Width, Height), from, to, 22f))
                g.FillPath(brush, gp);
            using (GraphicsPath gp = UiTheme.RoundRect(box, 18f))
            {
                g.SetClip(gp);
                using (SolidBrush glow = new SolidBrush(Color.FromArgb(20, 255, 255, 255)))
                    g.FillEllipse(glow, Width - 170, -110, 330, 300);
                g.ResetClip();
            }

            Rectangle icon = new Rectangle(22, 24, 52, 52);
            using (SolidBrush ib = new SolidBrush(Color.FromArgb(48, 255, 255, 255)))
                g.FillEllipse(ib, icon);
            using (Pen ip = new Pen(Color.FromArgb(80, 255, 255, 255), 1f))
                g.DrawEllipse(ip, icon);
            TextRenderer.DrawText(g, "☁", fIcon, icon, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            Color brandColor = BuddyForm.HeroBrand;
            TextRenderer.DrawText(g, "HOW 2 DJ · CLOUD", fBrand, new Rectangle(88, 13, 260, 18), brandColor,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, Lang.S("云端账号与同步", "Cloud account & sync"), fTitle,
                new Rectangle(88, 28, Width - 210, 30), Color.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            string subtitle = LoggedIn
                ? Lang.S("已登录：" + Email, "Signed in: " + Email)
                : Lang.S("未登录 · 登录后同步配置与接歌历史", "Signed out · Sign in to sync settings and history");
            TextRenderer.DrawText(g, subtitle, fSub, new Rectangle(88, 62, Width - 112, 22),
                BuddyForm.HeroSub,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            Rectangle close = CloseRect;
            if (closeHover || closeDown)
            {
                using (SolidBrush cb = new SolidBrush(Color.FromArgb(closeDown ? 74 : 48, 255, 255, 255)))
                    g.FillEllipse(cb, close);
            }
            using (Pen cp = new Pen(Color.White, 2f))
            {
                cp.StartCap = LineCap.Round;
                cp.EndCap = LineCap.Round;
                g.DrawLine(cp, close.X + 10, close.Y + 10, close.X + 22, close.Y + 22);
                g.DrawLine(cp, close.X + 22, close.Y + 10, close.X + 10, close.Y + 22);
            }
        }

        private Rectangle CloseRect { get { return new Rectangle(Width - 48, 14, 32, 32); } }

        public bool IsCloseHit(Point p) { return CloseRect.Contains(p); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool hover = CloseRect.Contains(e.Location);
            if (hover != closeHover)
            {
                closeHover = hover;
                Cursor = hover ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (closeHover || closeDown)
            {
                closeHover = false;
                closeDown = false;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && CloseRect.Contains(e.Location))
            {
                closeDown = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!closeDown) return;
            closeDown = false;
            Invalidate();
            if (e.Button == MouseButtons.Left && CloseRect.Contains(e.Location) && CloseClicked != null)
                CloseClicked(this, EventArgs.Empty);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                fBrand.Dispose();
                fTitle.Dispose();
                fSub.Dispose();
                fIcon.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
