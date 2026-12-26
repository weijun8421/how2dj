using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace SeratoBuddy
{
    class SetForm : Form
    {
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private readonly BuddyData data;
        private readonly Func<Track> getBaseTrack;
        private readonly Action onOpenCloud;

        private UiHero hero;
        private UiSegmented tabs;
        private UiCard cardSets, cardMeta, cardTracks, cardTimeline, cardPublic;
        private SetPreviewPanel preview;
        private SetTimelinePanel timeline;
        private UiListBox lstSets, lstPublic;
        private UiInput inputName, inputDesc, inputStyle, inputAuthor;
        private UiCheckBox chkPublic;
        private DataGridView grid;
        private Panel myPanel, publicPanel;
        private Label lblNameField, lblDescField, lblStyleField, lblAuthorField;
        private Label lblTracksHeading, lblTrackCount, lblStatus, lblFooter, lblPublicStatus;
        private UiButton btnNew, btnDelete, btnAddCurrent, btnSearchAdd, btnUp, btnDown, btnRemove;
        private UiButton btnStart, btnStop, btnPublish, btnClose, btnRefreshPublic, btnImportPublic;
        private System.Windows.Forms.Timer timer;

        private int selectedIndex = -1;
        private bool suppress;
        private bool dirty;
        private bool showingPublic;
        private bool publicLoaded;
        private bool publicLoading;
        private string publicError = "";
        private int publicRequest;
        private List<CloudSetInfo> publicSets = new List<CloudSetInfo>();
        private int colPlay, colTime;

        public SetForm(BuddyData data, Func<Track> getBaseTrack, Action onOpenCloud)
        {
            this.data = data;
            this.getBaseTrack = getBaseTrack;
            this.onOpenCloud = onOpenCloud;
            TopMost = data.TopMost;
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(1000, 740);
            Font = new Font("Microsoft YaHei UI", 9.5F);
            Text = Lang.S("HOW 2 DJ Set 管理", "HOW 2 DJ Set Manager");
            BackColor = BuddyForm.Bg;
            ForeColor = BuddyForm.TextMain;
            DoubleBuffered = true;

            hero = new UiHero();
            hero.Location = new Point(24, 16);
            hero.Size = new Size(952, 84);
            hero.Glyph = "♫";
            hero.Brand = "HOW 2 DJ · SET STUDIO";
            Controls.Add(hero);
            hero.CloseClicked += delegate { Close(); };
            hero.ActionClicked += delegate
            {
                if (onOpenCloud != null) onOpenCloud();
                RefreshAccountState();
            };
            hero.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                if (hero.IsCloseHit(e.Location) || hero.IsActionHit(e.Location)) return;
                ReleaseCapture();
                SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
            };

            tabs = new UiSegmented();
            tabs.Location = new Point(24, 114);
            tabs.Size = new Size(252, 36);
            Controls.Add(tabs);
            tabs.SelectedIndexChanged += delegate
            {
                if (tabs.SelectedIndex == 1) ShowPublicPanel(); else ShowMyPanel();
            };

            lblStatus = new Label();
            lblStatus.AutoSize = false;
            lblStatus.Location = new Point(480, 118);
            lblStatus.Size = new Size(496, 28);
            lblStatus.TextAlign = ContentAlignment.MiddleRight;
            lblStatus.AutoEllipsis = true;
            lblStatus.Font = new Font("Microsoft YaHei UI", 9F);
            lblStatus.Text = "";
            Controls.Add(lblStatus);

            myPanel = new Panel();
            myPanel.Location = new Point(24, 162);
            myPanel.Size = new Size(952, 514);
            myPanel.BackColor = BuddyForm.Bg;
            Controls.Add(myPanel);

            publicPanel = new Panel();
            publicPanel.Location = new Point(24, 162);
            publicPanel.Size = new Size(952, 514);
            publicPanel.BackColor = BuddyForm.Bg;
            publicPanel.Visible = false;
            Controls.Add(publicPanel);

            BuildMyPanel();
            BuildPublicPanel();

            lblFooter = new Label();
            lblFooter.AutoSize = false;
            lblFooter.Location = new Point(26, 700);
            lblFooter.Size = new Size(800, 20);
            lblFooter.Font = new Font("Microsoft YaHei UI", 8.25F);
            lblFooter.AutoEllipsis = true;
            Controls.Add(lblFooter);

            btnClose = MakeButton(this, "", 872, 690, 104, 36);
            btnClose.Tag = "ghost";
            btnClose.Click += delegate { Close(); };
            CancelButton = btnClose;

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 1000;
            timer.Tick += delegate { UpdateActiveLabel(); };
            timer.Start();

            FormClosing += delegate
            {
                SaveDirty();
                timer.Stop();
            };

            RefreshText();
            ApplyTheme();
            RefreshAccountState();
            RefreshSetList();
            ShowMyPanel();
            UpdateActiveLabel();

            Shown += delegate { UpdateWindowRegion(); };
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

        private Label MakeLabel(Control parent, string text, int x, int y, float size, bool bold)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(x, y);
            l.AutoSize = true;
            l.Font = new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular);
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

        private UiInput MakeInput(Control parent, int x, int y, int w, int h)
        {
            UiInput input = new UiInput();
            input.Location = new Point(x, y);
            input.Size = new Size(w, h);
            parent.Controls.Add(input);
            return input;
        }

        private void BuildMyPanel()
        {
            // ---- left: set library ----
            cardSets = new UiCard();
            cardSets.Location = new Point(0, 0);
            cardSets.Size = new Size(244, 514);
            myPanel.Controls.Add(cardSets);

            lstSets = new UiListBox();
            lstSets.Location = new Point(10, 62);
            lstSets.Size = new Size(224, 382);
            lstSets.SelectedIndexChanged += delegate { OnSetSelectionChanged(); };
            cardSets.Controls.Add(lstSets);

            btnNew = MakeButton(cardSets, "", 12, 462, 106, 36);
            btnNew.Tag = "primary";
            btnDelete = MakeButton(cardSets, "", 126, 462, 106, 36);
            btnNew.Click += delegate { NewSet(); };
            btnDelete.Click += delegate { DeleteSet(); };

            // ---- right top: metadata ----
            cardMeta = new UiCard();
            cardMeta.Location = new Point(260, 0);
            cardMeta.Size = new Size(692, 140);
            cardMeta.ShowHeader = false;
            myPanel.Controls.Add(cardMeta);

            lblNameField = MakeLabel(cardMeta, "", 24, 14, 8.5F, false);
            lblNameField.Name = "lblNameField";
            inputName = MakeInput(cardMeta, 24, 32, 250, 34);
            inputName.Inner.MaxLength = 80;

            lblStyleField = MakeLabel(cardMeta, "", 290, 14, 8.5F, false);
            lblStyleField.Name = "lblStyleField";
            inputStyle = MakeInput(cardMeta, 290, 32, 150, 34);
            inputStyle.Inner.MaxLength = 40;

            lblAuthorField = MakeLabel(cardMeta, "", 456, 14, 8.5F, false);
            lblAuthorField.Name = "lblAuthorField";
            inputAuthor = MakeInput(cardMeta, 456, 32, 212, 34);
            inputAuthor.Inner.MaxLength = 60;

            lblDescField = MakeLabel(cardMeta, "", 24, 78, 8.5F, false);
            lblDescField.Name = "lblDescField";
            inputDesc = MakeInput(cardMeta, 24, 95, 644, 34);
            inputDesc.Inner.MaxLength = 160;

            inputName.Inner.TextChanged += delegate { OnFieldChanged(); };
            inputStyle.Inner.TextChanged += delegate { OnFieldChanged(); };
            inputAuthor.Inner.TextChanged += delegate { OnFieldChanged(); };
            inputDesc.Inner.TextChanged += delegate { OnFieldChanged(); };
            inputName.Inner.Leave += delegate { SaveDirty(); };
            inputStyle.Inner.Leave += delegate { SaveDirty(); };
            inputAuthor.Inner.Leave += delegate { SaveDirty(); };
            inputDesc.Inner.Leave += delegate { SaveDirty(); };

            // ---- right middle: ordered track list ----
            cardTracks = new UiCard();
            cardTracks.Location = new Point(260, 152);
            cardTracks.Size = new Size(692, 256);
            cardTracks.ShowHeader = false;
            myPanel.Controls.Add(cardTracks);

            lblTracksHeading = MakeLabel(cardTracks, "", 22, 16, 9.5F, true);
            lblTrackCount = MakeLabel(cardTracks, "", 108, 18, 8.25F, false);

            btnAddCurrent = MakeButton(cardTracks, "", 226, 12, 124, 32);
            btnSearchAdd = MakeButton(cardTracks, "", 358, 12, 100, 32);
            btnUp = MakeButton(cardTracks, "", 466, 12, 62, 32);
            btnDown = MakeButton(cardTracks, "", 536, 12, 62, 32);
            btnRemove = MakeButton(cardTracks, "", 606, 12, 62, 32);
            btnAddCurrent.Tag = "primary";
            btnAddCurrent.Click += delegate { AddCurrentTrack(); };
            btnSearchAdd.Click += delegate { AddSearchTrack(); };
            btnUp.Click += delegate { MoveSelected(-1); };
            btnDown.Click += delegate { MoveSelected(1); };
            btnRemove.Click += delegate { RemoveSelectedItem(); };

            grid = new DataGridView();
            grid.Location = new Point(16, 52);
            grid.Size = new Size(660, 190);
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.AllowUserToResizeColumns = false;
            grid.RowHeadersVisible = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.BackgroundColor = BuddyForm.CardBg;
            grid.BorderStyle = BorderStyle.None;
            grid.EditMode = DataGridViewEditMode.EditOnEnter;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor = BuddyForm.Sep1Color;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = 38;
            grid.RowTemplate.Height = 38;
            grid.Font = new Font("Microsoft YaHei UI", 9.25F);
            grid.ShowCellToolTips = true;
            grid.ScrollBars = ScrollBars.None;
            cardTracks.Controls.Add(grid);

            colPlay = grid.Columns.Add("play", "");
            grid.Columns[colPlay].ReadOnly = false;
            colTime = grid.Columns.Add("time", "");
            grid.Columns[colTime].ReadOnly = true;
            DataGridViewTextBoxColumn c0 = new DataGridViewTextBoxColumn();
            c0.HeaderText = "#"; c0.ReadOnly = true; c0.Width = 38;
            c0.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            c0.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.Columns.Insert(0, c0);
            DataGridViewTextBoxColumn c1 = new DataGridViewTextBoxColumn();
            c1.HeaderText = ""; c1.ReadOnly = true; c1.Width = 216;
            c1.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            grid.Columns.Insert(1, c1);
            DataGridViewTextBoxColumn c2 = new DataGridViewTextBoxColumn();
            c2.HeaderText = ""; c2.ReadOnly = true; c2.Width = 138;
            c2.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            grid.Columns.Insert(2, c2);
            DataGridViewTextBoxColumn c3 = new DataGridViewTextBoxColumn();
            c3.HeaderText = "BPM"; c3.ReadOnly = true; c3.Width = 58;
            c3.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            c3.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.Columns.Insert(3, c3);
            grid.Columns["play"].Width = 84;
            grid.Columns["play"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            grid.Columns["play"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.Columns["time"].Width = 106;
            grid.Columns["time"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            grid.Columns["time"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.Columns[3].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.Columns["play"].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.Columns["time"].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            colPlay = grid.Columns["play"].Index;
            colTime = grid.Columns["time"].Index;
            grid.CellValueChanged += delegate(object sender, DataGridViewCellEventArgs e)
            {
                if (suppress) return;
                if (e.RowIndex < 0 || e.ColumnIndex != colPlay) return;
                MixSet set = SelectedSet();
                if (set == null || e.RowIndex >= set.Items.Count) return;
                SetItem it = set.Items[e.RowIndex];
                double value;
                if (!double.TryParse(Convert.ToString(grid.Rows[e.RowIndex].Cells[colPlay].Value), out value))
                    value = it.PlaySeconds;
                value = Math.Max(1, Math.Min(3600, Math.Round(value, 1)));
                it.PlaySeconds = value;
                suppress = true;
                grid.Rows[e.RowIndex].Cells[colPlay].Value = value.ToString("0.#", CultureInfo.InvariantCulture);
                suppress = false;
                dirty = true;
                data.SaveState();
                UpdateSchedule();
                UpdateActiveLabel();
            };
            grid.SelectionChanged += delegate { if (!suppress) UpdateControlStates(); };
            grid.MouseWheel += delegate(object sender, MouseEventArgs e)
            {
                if (grid.RowCount <= 4) return;
                int top = 0;
                try { top = Math.Max(0, grid.FirstDisplayedScrollingRowIndex); } catch { }
                int next = Math.Max(0, Math.Min(grid.RowCount - 4, top + (e.Delta > 0 ? -1 : 1)));
                if (next == top) return;
                try { grid.FirstDisplayedScrollingRowIndex = next; } catch { }
            };

            // ---- right bottom: live timeline and primary actions ----
            cardTimeline = new UiCard();
            cardTimeline.Location = new Point(260, 420);
            cardTimeline.Size = new Size(692, 96);
            cardTimeline.ShowHeader = false;
            myPanel.Controls.Add(cardTimeline);

            timeline = new SetTimelinePanel();
            timeline.Location = new Point(16, 14);
            timeline.Size = new Size(208, 68);
            cardTimeline.Controls.Add(timeline);

            btnStart = MakeButton(cardTimeline, "", 236, 30, 92, 36);
            btnStart.Tag = "primary";
            btnStop = MakeButton(cardTimeline, "", 336, 30, 84, 36);
            btnPublish = MakeButton(cardTimeline, "", 428, 30, 146, 36);
            btnStart.Click += delegate { StartSet(); };
            btnStop.Click += delegate { StopSet(); };
            btnPublish.Click += delegate { PublishSelected(); };

            chkPublic = new UiCheckBox();
            chkPublic.Location = new Point(582, 33);
            chkPublic.Size = new Size(104, 30);
            cardTimeline.Controls.Add(chkPublic);
            chkPublic.CheckedChanged += delegate
            {
                if (suppress) return;
                MixSet set = SelectedSet();
                if (set == null) return;
                set.IsPublic = chkPublic.Checked;
                dirty = true;
                data.SaveState();
                RefreshListRowBadge(set);
            };
        }

        private void BuildPublicPanel()
        {
            cardPublic = new UiCard();
            cardPublic.Location = new Point(0, 0);
            cardPublic.Size = new Size(308, 514);
            publicPanel.Controls.Add(cardPublic);

            lstPublic = new UiListBox();
            lstPublic.Location = new Point(10, 62);
            lstPublic.Size = new Size(288, 346);
            lstPublic.SelectedIndexChanged += delegate { UpdatePublicPreview(); };
            cardPublic.Controls.Add(lstPublic);

            lblPublicStatus = new Label();
            lblPublicStatus.AutoSize = false;
            lblPublicStatus.Location = new Point(16, 412);
            lblPublicStatus.Size = new Size(276, 24);
            lblPublicStatus.Font = new Font("Microsoft YaHei UI", 8.25F);
            lblPublicStatus.AutoEllipsis = true;
            cardPublic.Controls.Add(lblPublicStatus);

            btnRefreshPublic = MakeButton(cardPublic, "", 12, 444, 94, 36);
            btnImportPublic = MakeButton(cardPublic, "", 114, 444, 182, 36);
            btnImportPublic.Tag = "primary";
            btnRefreshPublic.Click += delegate { StartPublicFetch(true); };
            btnImportPublic.Click += delegate { ImportPublicSet(); };

            preview = new SetPreviewPanel();
            preview.Location = new Point(326, 0);
            preview.Size = new Size(626, 514);
            publicPanel.Controls.Add(preview);
        }

        private MixSet SelectedSet()
        {
            if (selectedIndex < 0 || selectedIndex >= data.Sets.Count) return null;
            return data.Sets[selectedIndex];
        }

        private UiListItem BuildSetItem(MixSet set)
        {
            string title = (set.Title ?? "").Trim();
            if (title.Length == 0) title = Lang.S("未命名 Set", "Untitled Set");
            bool active = data.ActiveSetId == set.LocalId && data.ActiveSetStartUnix > 0;
            string badge = "";
            bool accentBadge = true;
            if (active) badge = Lang.S("进行中", "LIVE");
            else if (set.IsPublic && !string.IsNullOrEmpty(set.CloudId)) badge = Lang.S("已公开", "PUBLIC");
            else if (!string.IsNullOrEmpty(set.CloudId)) { badge = Lang.S("仅云端", "PRIVATE"); accentBadge = false; }
            string subtitle;
            if (set.Items.Count == 0)
                subtitle = Lang.S("还没有曲目", "No tracks yet");
            else
            {
                double total = 0;
                foreach (SetItem it in set.Items) total += Math.Max(1, it.PlaySeconds);
                subtitle = Lang.S(set.Items.Count + " 首 · " + BuddyData.FormatSec((long)Math.Round(total)),
                    set.Items.Count + (set.Items.Count == 1 ? " track · " : " tracks · ") + BuddyData.FormatSec((long)Math.Round(total)));
            }
            return new UiListItem(title, subtitle, badge, accentBadge);
        }

        private void RefreshListRowBadge(MixSet set)
        {
            if (suppress || set == null) return;
            int idx = data.Sets.IndexOf(set);
            if (idx >= 0 && idx < lstSets.Items.Count)
            {
                suppress = true;
                lstSets.Items[idx] = BuildSetItem(set);
                suppress = false;
                lstSets.Invalidate();
            }
        }

        private void RefreshSetList()
        {
            string keepId = SelectedSet() != null ? SelectedSet().LocalId : data.ActiveSetId;
            suppress = true;
            lstSets.BeginUpdate();
            lstSets.Items.Clear();
            foreach (MixSet s in data.Sets) lstSets.Items.Add(BuildSetItem(s));
            lstSets.EndUpdate();
            suppress = false;
            int idx = -1;
            for (int i = 0; i < data.Sets.Count; i++)
                if (data.Sets[i].LocalId == keepId) { idx = i; break; }
            if (idx < 0 && data.Sets.Count > 0) idx = 0;
            if (idx >= 0) lstSets.SelectedIndex = idx;
            else
            {
                selectedIndex = -1;
                LoadSelectedSet();
            }
        }

        private void OnSetSelectionChanged()
        {
            if (suppress) return;
            if (dirty) data.SaveState();
            selectedIndex = lstSets.SelectedIndex;
            LoadSelectedSet();
        }

        private void LoadSelectedSet()
        {
            suppress = true;
            MixSet set = SelectedSet();
            grid.Rows.Clear();
            if (set == null)
            {
                inputName.Text = "";
                inputDesc.Text = "";
                inputStyle.Text = "";
                inputAuthor.Text = "";
                chkPublic.Checked = false;
                lblTrackCount.Text = "";
                lblStatus.Text = data.Sets.Count == 0
                    ? Lang.S("还没有 Set，点击「新建」开始。", "No sets yet - click New to start.")
                    : "";
                suppress = false;
                dirty = false;
                UpdateSchedule();
                UpdateActiveLabel();
                UpdateControlStates();
                return;
            }
            inputName.Text = set.Title ?? "";
            inputDesc.Text = set.Description ?? "";
            inputStyle.Text = set.Style ?? "";
            inputAuthor.Text = set.Author ?? "";
            chkPublic.Checked = set.IsPublic;
            for (int i = 0; i < set.Items.Count; i++)
            {
                SetItem it = set.Items[i];
                grid.Rows.Add((i + 1).ToString(), it.Title, it.Artist, it.Bpm > 0 ? it.Bpm.ToString("0.#") : "",
                    it.PlaySeconds.ToString("0.#", CultureInfo.InvariantCulture), "");
            }
            suppress = false;
            dirty = false;
            lblStatus.Text = "";
            if (set.Items.Count == 0) lblTrackCount.Text = Lang.S("暂无曲目", "No tracks");
            else if (set.Items.Count > 4) lblTrackCount.Text = Lang.S(set.Items.Count + " 首 · 滚轮查看全部", set.Items.Count + " tracks · scroll to view");
            else lblTrackCount.Text = Lang.S(set.Items.Count + " 首曲目", set.Items.Count + (set.Items.Count == 1 ? " track" : " tracks"));
            UpdateSchedule();
            UpdateActiveLabel();
            UpdateControlStates();
        }

        private void SaveDirty()
        {
            if (!dirty) return;
            MixSet set = SelectedSet();
            if (set != null)
            {
                set.Title = (inputName.Text ?? "").Trim();
                set.Description = (inputDesc.Text ?? "").Trim();
                set.Style = (inputStyle.Text ?? "").Trim();
                set.Author = (inputAuthor.Text ?? "").Trim();
                set.IsPublic = chkPublic.Checked;
                set.UpdatedAt = data.UnixNow();
            }
            data.SaveState();
            dirty = false;
        }

        private void OnFieldChanged()
        {
            if (suppress) return;
            MixSet set = SelectedSet();
            if (set == null) return;
            set.Title = (inputName.Text ?? "").Trim();
            set.Description = (inputDesc.Text ?? "").Trim();
            set.Style = (inputStyle.Text ?? "").Trim();
            set.Author = (inputAuthor.Text ?? "").Trim();
            dirty = true;
            if (selectedIndex >= 0 && selectedIndex < lstSets.Items.Count)
            {
                suppress = true;
                lstSets.Items[selectedIndex] = BuildSetItem(set);
                suppress = false;
                lstSets.Invalidate();
            }
        }

        private void UpdateControlStates()
        {
            if (grid == null || btnDelete == null) return;
            MixSet set = SelectedSet();
            bool has = set != null;
            bool active = has && data.ActiveSetId == set.LocalId && data.ActiveSetStartUnix > 0;
            bool hasTracks = has && set.Items.Count > 0;
            bool row = has && grid.CurrentRow != null;
            btnDelete.Enabled = has;
            btnStart.Enabled = has && set.Items.Count > 0 && !active;
            btnStop.Enabled = active;
            btnPublish.Enabled = has;
            chkPublic.Enabled = has;
            btnUp.Enabled = row && grid.CurrentRow.Index > 0;
            btnDown.Enabled = row && grid.CurrentRow.Index < set.Items.Count - 1;
            btnRemove.Enabled = row && hasTracks;
        }

        private void NewSet()
        {
            SaveDirty();
            MixSet s = new MixSet();
            s.LocalId = Guid.NewGuid().ToString("N");
            s.Title = Lang.S("未命名 Set", "Untitled Set");
            s.Author = data.CloudDisplayName;
            s.UpdatedAt = data.UnixNow();
            data.Sets.Add(s);
            data.SaveState();
            RefreshSetList();
            if (data.Sets.Count > 0)
            {
                lstSets.SelectedIndex = data.Sets.Count - 1;
                inputName.Inner.Focus();
                inputName.Inner.SelectAll();
                lblStatus.Text = Lang.S("新 Set 已创建，填写名称并添加曲目。", "New set created. Name it and add some tracks.");
            }
        }

        private void DeleteSet()
        {
            MixSet set = SelectedSet();
            if (set == null) return;
            if (MessageBox.Show(this, Lang.S("删除这个 Set？", "Delete this set?"), Text,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            if (data.ActiveSetId == set.LocalId)
            {
                data.ActiveSetId = "";
                data.ActiveSetStartUnix = 0;
            }
            if (!string.IsNullOrEmpty(set.CloudId) && data.IsCloudLoggedIn)
            {
                string err;
                if (data.CloudEnsureToken(out err))
                {
                    try { new CloudClient(data.CloudAccessToken).DeleteSet(set.CloudId, out err); } catch { }
                }
            }
            data.Sets.RemoveAt(selectedIndex);
            selectedIndex = -1;
            dirty = false;
            data.SaveState();
            RefreshSetList();
        }

        private void AddCurrentTrack()
        {
            Track t = getBaseTrack != null ? getBaseTrack() : null;
            if (t == null)
            {
                MessageBox.Show(this, Lang.S("当前没有可添加的歌曲。先播放或选中一首歌。", "No current track to add. Play or select a track first."), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            AddTrack(t);
        }

        private void AddSearchTrack()
        {
            using (TrackPickForm pf = new TrackPickForm(data))
            {
                if (pf.ShowDialog(this) == DialogResult.OK && pf.SelectedTrack != null)
                    AddTrack(pf.SelectedTrack);
            }
        }

        private void AddTrack(Track t)
        {
            if (t == null) return;
            if (SelectedSet() == null) NewSet();
            MixSet set = SelectedSet();
            if (set == null) return;
            SetItem it = new SetItem();
            it.TrackKey = t.CloudKey ?? "";
            it.LocalTrackId = t.Id;
            it.Title = t.Name ?? "";
            it.Artist = t.Artist ?? "";
            it.Album = t.Album ?? "";
            it.Bpm = t.Bpm;
            it.Key = t.Key ?? "";
            it.LengthSeconds = t.LengthMs / 1000.0;
            it.PlaySeconds = data.SuggestedPlaySeconds(t);
            set.Items.Add(it);
            set.UpdatedAt = data.UnixNow();
            int idx = selectedIndex;
            data.SaveState();
            dirty = false;
            LoadSelectedSet();
            if (idx >= 0 && idx < lstSets.Items.Count)
            {
                lstSets.Items[idx] = BuildSetItem(set);
                lstSets.Invalidate();
            }
            if (grid.Rows.Count > 0) grid.CurrentCell = grid.Rows[grid.Rows.Count - 1].Cells[0];
            lblStatus.Text = Lang.S("已添加《" + it.Title + "》", "Added \"" + it.Title + "\"");
        }

        private void MoveSelected(int delta)
        {
            MixSet set = SelectedSet();
            if (set == null || grid.CurrentRow == null) return;
            int i = grid.CurrentRow.Index;
            int j = i + delta;
            if (j < 0 || j >= set.Items.Count) return;
            SetItem tmp = set.Items[i];
            set.Items[i] = set.Items[j];
            set.Items[j] = tmp;
            set.UpdatedAt = data.UnixNow();
            dirty = false;
            data.SaveState();
            LoadSelectedSet();
            if (j >= 0 && j < grid.Rows.Count) grid.CurrentCell = grid.Rows[j].Cells[0];
            lblStatus.Text = Lang.S("曲目顺序已更新。", "Track order updated.");
        }

        private void RemoveSelectedItem()
        {
            MixSet set = SelectedSet();
            if (set == null || grid.CurrentRow == null) return;
            int i = grid.CurrentRow.Index;
            if (i < 0 || i >= set.Items.Count) return;
            string removed = set.Items[i].Title;
            set.Items.RemoveAt(i);
            set.UpdatedAt = data.UnixNow();
            dirty = false;
            data.SaveState();
            int idx = selectedIndex;
            LoadSelectedSet();
            if (idx >= 0 && idx < lstSets.Items.Count)
            {
                lstSets.Items[idx] = BuildSetItem(set);
                lstSets.Invalidate();
            }
            UpdateSchedule();
            lblStatus.Text = Lang.S("已从 Set 移除《" + removed + "》", "Removed \"" + removed + "\" from the set.");
        }

        private void UpdateSchedule()
        {
            MixSet set = SelectedSet();
            if (set == null || grid.Rows.Count == 0) return;
            bool active = data.ActiveSetId == set.LocalId && data.ActiveSetStartUnix > 0;
            double cumulative = 0;
            for (int i = 0; i < set.Items.Count && i < grid.Rows.Count; i++)
            {
                SetItem it = set.Items[i];
                double cut = cumulative + Math.Max(1, it.PlaySeconds);
                string text;
                if (active)
                {
                    DateTime dt = DateTimeOffset.FromUnixTimeSeconds(data.ActiveSetStartUnix + (long)Math.Round(cut)).LocalDateTime;
                    text = dt.ToString("HH:mm:ss");
                }
                else
                {
                    text = (i == set.Items.Count - 1 ? Lang.S("结束 ", "End ") : "+") + BuddyData.FormatSec((long)Math.Round(cut));
                }
                grid.Rows[i].Cells[colTime].Value = text;
                cumulative = cut;
            }
        }

        private void StartSet()
        {
            SaveDirty();
            MixSet set = SelectedSet();
            if (set == null || set.Items.Count == 0)
            {
                MessageBox.Show(this, Lang.S("先给这个 Set 添加歌曲。", "Add some tracks to this set first."), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            data.ActiveSetId = set.LocalId;
            data.ActiveSetStartUnix = data.UnixNow();
            data.SaveState();
            UpdateSchedule();
            UpdateActiveLabel();
            UpdateControlStates();
            if (selectedIndex >= 0 && selectedIndex < lstSets.Items.Count)
            {
                suppress = true;
                lstSets.Items[selectedIndex] = BuildSetItem(set);
                suppress = false;
                lstSets.Invalidate();
            }
            lblStatus.Text = Lang.S("本场已开始，时间轴正在运行。", "Set started. The timeline is running.");
        }

        private void StopSet()
        {
            MixSet before = null;
            for (int i = 0; i < data.Sets.Count; i++)
                if (data.Sets[i].LocalId == data.ActiveSetId) { before = data.Sets[i]; break; }
            data.ActiveSetId = "";
            data.ActiveSetStartUnix = 0;
            data.SaveState();
            UpdateSchedule();
            UpdateActiveLabel();
            UpdateControlStates();
            if (before != null)
            {
                int bi = data.Sets.IndexOf(before);
                if (bi >= 0 && bi < lstSets.Items.Count)
                {
                    suppress = true;
                    lstSets.Items[bi] = BuildSetItem(before);
                    suppress = false;
                    lstSets.Invalidate();
                }
            }
            lblStatus.Text = Lang.S("本场已停止，曲目与顺序仍然保留。", "Set stopped. Tracks and order are kept.");
        }

        private void UpdateActiveLabel()
        {
            if (timeline == null) return;
            MixSet active = null;
            for (int i = 0; i < data.Sets.Count; i++)
                if (data.Sets[i].LocalId == data.ActiveSetId) { active = data.Sets[i]; break; }
            if (active == null || data.ActiveSetStartUnix <= 0 || active.Items.Count == 0)
            {
                timeline.SetContent("TIMELINE", Lang.S("本场未开始", "Set not started"),
                    Lang.S("点击「开始本场」按计划提醒切歌", "Press Start set to follow the plan"), 0f, 0);
                return;
            }
            double elapsed = Math.Max(0, data.UnixNow() - data.ActiveSetStartUnix);
            double total = 0;
            for (int i = 0; i < active.Items.Count; i++) total += Math.Max(1, active.Items[i].PlaySeconds);
            string title = string.IsNullOrEmpty(active.Title) ? Lang.S("未命名 Set", "Untitled Set") : active.Title;
            if (elapsed >= total)
            {
                timeline.SetContent(Lang.S("✓ 本场已完成", "✓ SET COMPLETE"), title,
                    Lang.S("共 " + active.Items.Count + " 首 · 总时长 " + BuddyData.FormatSec((long)Math.Round(total)),
                        active.Items.Count + " tracks · " + BuddyData.FormatSec((long)Math.Round(total))), 1f, 2);
                return;
            }
            double acc = 0;
            int cur = 0;
            double nextStart = total;
            for (int i = 0; i < active.Items.Count; i++)
            {
                double dur = Math.Max(1, active.Items[i].PlaySeconds);
                if (elapsed >= acc && elapsed < acc + dur) { cur = i; nextStart = acc + dur; break; }
                acc += dur;
            }
            SetItem curItem = active.Items[cur];
            string curName = string.IsNullOrEmpty(curItem.Title) ? Lang.S("未命名", "Untitled") : curItem.Title;
            long remain = (long)Math.Ceiling(Math.Max(0, nextStart - elapsed));
            float progress = total > 0 ? (float)Math.Max(0, Math.Min(1, elapsed / total)) : 0f;
            string eyebrow = Lang.S("● 本场进行中 · " + title, "● LIVE · " + title);
            string headline = (cur + 1) + "/" + active.Items.Count + " · " + curName;
            string sub;
            if (cur >= active.Items.Count - 1)
                sub = Lang.S("最后一首 · 剩余 " + BuddyData.FormatSec(remain), "Last track · " + BuddyData.FormatSec(remain) + " left");
            else
            {
                SetItem nextItem = active.Items[cur + 1];
                string nextName = string.IsNullOrEmpty(nextItem.Title) ? Lang.S("未命名", "Untitled") : nextItem.Title;
                sub = Lang.S("下一首 " + nextName + " · " + BuddyData.FormatSec(remain) + " 后切", "Next " + nextName + " · cut in " + BuddyData.FormatSec(remain));
            }
            timeline.SetContent(eyebrow, headline, sub, progress, 1);
        }

        private void PublishSelected()
        {
            SaveDirty();
            MixSet set = SelectedSet();
            if (set == null) return;
            if (!data.IsCloudLoggedIn)
            {
                if (onOpenCloud != null) onOpenCloud();
                RefreshAccountState();
                if (!data.IsCloudLoggedIn) return;
            }
            if (string.IsNullOrEmpty(set.Author))
                set.Author = string.IsNullOrEmpty(data.CloudDisplayName) ? data.CloudEmail : data.CloudDisplayName;
            string err;
            if (!data.CloudEnsureToken(out err))
            {
                MessageBox.Show(this, Lang.S("云端登录已失效：", "Cloud session expired: ") + err, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Cursor = Cursors.WaitCursor;
            string cloudId = "";
            bool ok = false;
            try
            {
                CloudClient c = new CloudClient(data.CloudAccessToken);
                cloudId = c.PublishSet(set, data.CloudUserId, out err);
                ok = !string.IsNullOrEmpty(cloudId);
                if (ok)
                {
                    set.CloudId = cloudId;
                    if (set.IsPublic) set.PublishedAt = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
                    data.SaveState();
                }
            }
            catch (Exception ex) { err = ex.Message; }
            finally { Cursor = Cursors.Default; }
            if (!ok)
            {
                lblStatus.Text = Lang.S("发布失败：", "Publish failed: ") + err;
                MessageBox.Show(this, lblStatus.Text, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            RefreshSetList();
            lblStatus.Text = set.IsPublic
                ? Lang.S("已发布，其他人可在公共 Set 中看到并导入。", "Published. Others can now discover and import it.")
                : Lang.S("已安全保存到云端（仅自己可见）。", "Saved privately to the cloud.");
            MessageBox.Show(this, lblStatus.Text, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ShowMyPanel()
        {
            showingPublic = false;
            myPanel.Visible = true;
            publicPanel.Visible = false;
            UpdateModeButtons();
            RefreshSetList();
            LoadSelectedSet();
        }

        private void ShowPublicPanel()
        {
            showingPublic = true;
            myPanel.Visible = false;
            publicPanel.Visible = true;
            UpdateModeButtons();
            if (!publicLoaded && !publicLoading) StartPublicFetch(true);
            else UpdatePublicList();
        }

        private void UpdateModeButtons()
        {
            if (tabs != null) tabs.SelectedIndex = showingPublic ? 1 : 0;
        }

        private void StartPublicFetch(bool force)
        {
            if (publicLoading && !force) return;
            publicRequest++;
            publicLoading = true;
            publicError = "";
            publicLoaded = false;
            int req = publicRequest;
            btnRefreshPublic.Enabled = false;
            lblPublicStatus.Text = Lang.S("正在读取公共 Set…", "Loading public sets…");
            preview.SetMessage(Lang.S("正在从云端读取公共 Set…", "Loading public sets from the cloud…"), false);
            ThreadPool.QueueUserWorkItem(delegate
            {
                string err;
                List<CloudSetInfo> list;
                try { list = new CloudClient().ListPublicSets(50, out err); }
                catch (Exception ex) { list = new List<CloudSetInfo>(); err = ex.Message; }
                try
                {
                    if (IsDisposed) return;
                    BeginInvoke(new Action(delegate
                    {
                        if (req != publicRequest) return;
                        publicLoading = false;
                        publicLoaded = true;
                        publicSets = list ?? new List<CloudSetInfo>();
                        publicError = err ?? "";
                        btnRefreshPublic.Enabled = true;
                        UpdatePublicList();
                        if (publicError.Length > 0) lblPublicStatus.Text = publicError;
                        else if (publicSets.Count == 0) lblPublicStatus.Text = Lang.S("云端还没有公开 Set。", "No public sets yet.");
                        else lblPublicStatus.Text = Lang.S("发现 " + publicSets.Count + " 个公开 Set", publicSets.Count + (publicSets.Count == 1 ? " public set" : " public sets"));
                    }));
                }
                catch { }
            });
        }

        private void UpdatePublicList()
        {
            suppress = true;
            lstPublic.BeginUpdate();
            lstPublic.Items.Clear();
            foreach (CloudSetInfo s in publicSets)
            {
                string title = string.IsNullOrEmpty(s.Title) ? Lang.S("未命名 Set", "Untitled Set") : s.Title;
                string author = string.IsNullOrEmpty(s.AuthorName) ? Lang.S("匿名", "anonymous") : s.AuthorName;
                double total = 0;
                foreach (SetItem it in s.Items) total += Math.Max(1, it.PlaySeconds);
                string sub = author + " · " + s.Items.Count + Lang.S(" 首", " tracks");
                if (total > 0) sub += " · " + BuddyData.FormatSec((long)Math.Round(total));
                string badge = string.IsNullOrEmpty(s.Style) ? "" : s.Style.Trim();
                lstPublic.Items.Add(new UiListItem(title, sub, badge, true));
            }
            lstPublic.EndUpdate();
            suppress = false;
            if (lstPublic.Items.Count > 0)
            {
                if (lstPublic.SelectedIndex < 0) lstPublic.SelectedIndex = 0;
                else UpdatePublicPreview();
            }
            else
            {
                string msg = publicError.Length > 0 ? publicError : Lang.S("云端还没有公开 Set。", "No public sets yet.");
                preview.SetMessage(msg, publicError.Length > 0);
            }
        }

        private void UpdatePublicPreview()
        {
            int idx = lstPublic.SelectedIndex;
            if (idx < 0 || idx >= publicSets.Count)
            {
                preview.SetMessage(Lang.S("选择一个公共 Set 查看曲目编排。", "Choose a public set to preview its tracklist."), false);
                return;
            }
            preview.SetSet(publicSets[idx]);
        }

        private void ImportPublicSet()
        {
            int idx = lstPublic.SelectedIndex;
            if (idx < 0 || idx >= publicSets.Count)
            {
                MessageBox.Show(this, Lang.S("先选择一个公共 Set。", "Select a public set first."), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            CloudSetInfo src = publicSets[idx];
            MixSet s = new MixSet();
            s.LocalId = Guid.NewGuid().ToString("N");
            s.Title = src.Title;
            s.Description = src.Description;
            s.Style = src.Style;
            s.Author = src.AuthorName;
            s.IsPublic = false;
            s.UpdatedAt = data.UnixNow();
            foreach (SetItem it in src.Items)
            {
                SetItem copy = new SetItem();
                copy.TrackKey = it.TrackKey;
                Track local = data.FindByCloudKey(it.TrackKey);
                copy.LocalTrackId = local != null ? local.Id : 0;
                copy.Title = it.Title;
                copy.Artist = it.Artist;
                copy.Album = it.Album;
                copy.Bpm = it.Bpm;
                copy.Key = it.Key;
                copy.LengthSeconds = it.LengthSeconds;
                copy.PlaySeconds = it.PlaySeconds;
                s.Items.Add(copy);
            }
            data.Sets.Add(s);
            data.SaveState();
            RefreshSetList();
            ShowMyPanel();
            RefreshSetList();
            if (data.Sets.Count > 0)
            {
                selectedIndex = data.Sets.Count - 1;
                lstSets.SelectedIndex = selectedIndex;
                LoadSelectedSet();
            }
            lblStatus.Text = Lang.S("已导入到「我的 Set」，可以继续调整或开始本场。", "Imported into My Sets. You can adjust it or start the set.");
        }

        private void RefreshAccountState()
        {
            if (hero == null) return;
            if (data.IsCloudLoggedIn)
                hero.Subtitle = Lang.S("云端已连接 · " + data.CloudEmail, "Cloud connected · " + data.CloudEmail);
            else
                hero.Subtitle = Lang.S("本地模式 · 登录后可在云端备份和分享 Set", "Local mode · sign in to back up and share sets");
            hero.ActionText = Lang.S("云端账号…", "Cloud account…");
            hero.Invalidate();
        }

        private void RefreshText()
        {
            Text = Lang.S("HOW 2 DJ Set 管理", "HOW 2 DJ Set Manager");
            hero.Title = Lang.S("Set 编排与分享", "Set studio & sharing");
            tabs.Items = new string[] { Lang.S("我的 Set", "My Sets"), Lang.S("公共 Set", "Public Sets") };
            cardSets.Title = Lang.S("我的合集", "My library");
            cardPublic.Title = Lang.S("云端广场", "Public library");
            btnNew.Text = Lang.S("新建", "New");
            btnDelete.Text = Lang.S("删除", "Delete");
            btnAddCurrent.Text = Lang.S("添加当前歌曲", "Add current");
            btnSearchAdd.Text = Lang.S("搜索添加", "Search…");
            btnUp.Text = Lang.S("上移", "Up");
            btnDown.Text = Lang.S("下移", "Down");
            btnRemove.Text = Lang.S("移除", "Remove");
            btnStart.Text = Lang.S("开始本场", "Start set");
            btnStop.Text = Lang.S("停止本场", "Stop set");
            btnPublish.Text = Lang.S("发布/更新到云端", "Publish / update");
            chkPublic.Text = Lang.S("公开到云端", "Public");
            btnClose.Text = Lang.S("关闭", "Close");
            btnRefreshPublic.Text = Lang.S("刷新", "Refresh");
            btnImportPublic.Text = Lang.S("导入选中 Set", "Import selected");
            lblNameField.Text = Lang.S("名称", "Name");
            lblStyleField.Text = Lang.S("风格", "Style");
            lblAuthorField.Text = Lang.S("作者", "Author");
            lblDescField.Text = Lang.S("备注", "Description");
            lblTracksHeading.Text = Lang.S("曲目编排", "Track order");
            lblFooter.Text = Lang.S("所有更改会自动保存在本机 · 只有点击「发布/更新到云端」才会同步云端",
                "Changes are saved locally as you type · Cloud is updated only when you publish");
            grid.Columns[0].HeaderText = "#";
            grid.Columns[1].HeaderText = Lang.S("歌曲", "Track");
            grid.Columns[2].HeaderText = Lang.S("艺人", "Artist");
            grid.Columns[3].HeaderText = "BPM";
            grid.Columns[4].HeaderText = Lang.S("切歌(秒)", "Cut (sec)");
            grid.Columns[5].HeaderText = Lang.S("计划切歌", "Planned cut");
            grid.Columns[colPlay].ToolTipText = Lang.S("点击数字可直接修改这首歌计划播放的秒数（1–3600）。", "Click a number to edit how many seconds this track should play (1-3600).");
            UpdateModeButtons();
            RefreshAccountState();
            preview.Invalidate();
            timeline.Invalidate();
            Invalidate(true);
        }

        private void ApplyTheme()
        {
            BackColor = BuddyForm.Bg;
            ForeColor = BuddyForm.TextMain;
            hero.BackColor = BuddyForm.Bg;
            hero.Invalidate();
            tabs.ApplyTheme();
            myPanel.BackColor = BuddyForm.Bg;
            publicPanel.BackColor = BuddyForm.Bg;
            UiCard[] cards = { cardSets, cardMeta, cardTracks, cardTimeline, cardPublic };
            foreach (UiCard c in cards) if (c != null) c.ApplyTheme();
            lblStatus.BackColor = BuddyForm.Bg;
            lblStatus.ForeColor = BuddyForm.TextSub;
            lblFooter.BackColor = BuddyForm.Bg;
            lblFooter.ForeColor = BuddyForm.TextSub;
            Label[] metaLabels = { lblNameField, lblDescField, lblStyleField, lblAuthorField, lblTracksHeading, lblTrackCount, lblPublicStatus };
            foreach (Label l in metaLabels)
            {
                if (l == null) continue;
                l.BackColor = BuddyForm.CardBg;
                l.ForeColor = (l == lblNameField || l == lblDescField || l == lblStyleField || l == lblAuthorField || l == lblTrackCount || l == lblPublicStatus) ? BuddyForm.TextSub : BuddyForm.TextMain;
            }
            UiInput[] inputs = { inputName, inputDesc, inputStyle, inputAuthor };
            foreach (UiInput i in inputs) if (i != null) i.ApplyTheme();
            UiButton[] buttons = { btnNew, btnDelete, btnAddCurrent, btnSearchAdd, btnUp, btnDown, btnRemove, btnStart, btnStop, btnPublish, btnClose, btnRefreshPublic, btnImportPublic };
            foreach (UiButton b in buttons)
            {
                if (b == null) continue;
                string tag = b.Tag as string;
                b.ApplyTheme(tag == "primary", tag == "ghost");
            }
            if (chkPublic != null) chkPublic.ApplyTheme(BuddyForm.CardBg);
            if (lstSets != null) lstSets.ApplyTheme(BuddyForm.CardBg);
            if (lstPublic != null) lstPublic.ApplyTheme(BuddyForm.CardBg);
            if (timeline != null) timeline.ApplyTheme();
            if (preview != null) preview.ApplyTheme();
            ApplyGridTheme();
            Invalidate(true);
        }

        private void ApplyGridTheme()
        {
            if (grid == null) return;
            bool dark = BuddyForm.TextMain.R > 127;
            Color selection = UiTheme.Mix(BuddyForm.CardBg, BuddyForm.Accent, dark ? 0.20f : 0.16f);
            Color altFill = UiTheme.Mix(BuddyForm.CardBg, BuddyForm.Bg, dark ? 0.22f : 0.35f);
            Color headerFill = UiTheme.Mix(BuddyForm.CardBg, BuddyForm.CardHover, dark ? 0.74f : 0.62f);
            grid.BackgroundColor = BuddyForm.CardBg;
            grid.GridColor = BuddyForm.Sep1Color;

            DataGridViewCellStyle baseStyle = new DataGridViewCellStyle();
            baseStyle.BackColor = BuddyForm.CardBg;
            baseStyle.ForeColor = BuddyForm.TextMain;
            baseStyle.SelectionBackColor = selection;
            baseStyle.SelectionForeColor = BuddyForm.TextMain;
            baseStyle.Font = new Font("Microsoft YaHei UI", 9.25F);
            baseStyle.Padding = new Padding(4, 0, 4, 0);
            grid.DefaultCellStyle = baseStyle;

            DataGridViewCellStyle altStyle = new DataGridViewCellStyle();
            altStyle.BackColor = altFill;
            altStyle.ForeColor = BuddyForm.TextMain;
            altStyle.SelectionBackColor = selection;
            altStyle.SelectionForeColor = BuddyForm.TextMain;
            altStyle.Font = new Font("Microsoft YaHei UI", 9.25F);
            altStyle.Padding = new Padding(4, 0, 4, 0);
            grid.AlternatingRowsDefaultCellStyle = altStyle;

            DataGridViewCellStyle rowStyle = new DataGridViewCellStyle();
            rowStyle.BackColor = BuddyForm.CardBg;
            rowStyle.ForeColor = BuddyForm.TextMain;
            rowStyle.SelectionBackColor = selection;
            rowStyle.SelectionForeColor = BuddyForm.TextMain;
            grid.RowsDefaultCellStyle = rowStyle;

            DataGridViewCellStyle headStyle = new DataGridViewCellStyle();
            headStyle.BackColor = headerFill;
            headStyle.ForeColor = BuddyForm.TextSub;
            headStyle.SelectionBackColor = headerFill;
            headStyle.SelectionForeColor = BuddyForm.TextSub;
            headStyle.Font = new Font("Microsoft YaHei UI", 8.25F, FontStyle.Bold);
            headStyle.Padding = new Padding(4, 0, 4, 0);
            grid.ColumnHeadersDefaultCellStyle = headStyle;

            grid.EnableHeadersVisualStyles = false;
            Color editFill = UiTheme.Mix(BuddyForm.CardBg, BuddyForm.Accent, dark ? 0.09f : 0.08f);
            DataGridViewCellStyle playStyle = new DataGridViewCellStyle();
            playStyle.BackColor = editFill;
            playStyle.ForeColor = BuddyForm.TextMain;
            playStyle.SelectionBackColor = UiTheme.Mix(selection, BuddyForm.Accent, 0.10f);
            playStyle.SelectionForeColor = BuddyForm.TextMain;
            playStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.Columns[colPlay].DefaultCellStyle = playStyle;

            DataGridViewCellStyle timeStyle = new DataGridViewCellStyle();
            timeStyle.ForeColor = BuddyForm.Accent;
            timeStyle.SelectionForeColor = Color.White;
            timeStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.Columns[colTime].DefaultCellStyle = timeStyle;

            DataGridViewCellStyle centerStyle = new DataGridViewCellStyle();
            centerStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.Columns[0].DefaultCellStyle = centerStyle;
            grid.Columns[1].DefaultCellStyle.Padding = new Padding(8, 0, 4, 0);
            grid.Columns[2].DefaultCellStyle.ForeColor = BuddyForm.TextSub;
            DataGridViewCellStyle centerPlain = new DataGridViewCellStyle();
            centerPlain.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.Columns[3].DefaultCellStyle = centerPlain;
            grid.Invalidate(true);
        }

        public void ApplyThemeFromMain()
        {
            ApplyTheme();
            RefreshText();
            RefreshAccountState();
            UpdateActiveLabel();
        }

        public void ApplyLanguageFromMain()
        {
            RefreshText();
            if (!showingPublic) RefreshSetList();
            if (publicLoaded) UpdatePublicList();
            preview.Invalidate();
            UpdateActiveLabel();
        }
    }

    // Compact live strip inside the timeline card: status eyebrow, current track and progress.
    class SetTimelinePanel : Control
    {
        private readonly Font fEyebrow = new Font("Microsoft YaHei UI", 7.5F, FontStyle.Bold);
        private readonly Font fHeadline = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        private readonly Font fSub = new Font("Microsoft YaHei UI", 8.25F);
        private string eyebrow = "TIMELINE", headline = "", subline = "";
        private float progress;
        private int kind;

        public SetTimelinePanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = BuddyForm.CardBg;
        }

        public void ApplyTheme() { BackColor = BuddyForm.CardBg; Invalidate(); }

        public void SetContent(string eyebrowText, string headlineText, string subText, float progressValue, int stateKind)
        {
            eyebrow = eyebrowText ?? ""; headline = headlineText ?? ""; subline = subText ?? "";
            progress = Math.Max(0f, Math.Min(1f, progressValue)); kind = stateKind;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush clear = new SolidBrush(BackColor)) g.FillRectangle(clear, ClientRectangle);
            Color eyebrowColor = kind == 0 ? BuddyForm.TextSub : BuddyForm.Good;
            TextRenderer.DrawText(g, eyebrow, fEyebrow, new Rectangle(0, 0, Width, 15), eyebrowColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(g, headline, fHeadline, new Rectangle(0, 14, Width, 22), BuddyForm.TextMain,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(g, subline, fSub, new Rectangle(0, 35, Width, 18), kind == 1 ? BuddyForm.Accent : BuddyForm.TextSub,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            RectangleF track = new RectangleF(0f, 60f, Width, 5f);
            using (GraphicsPath gp = UiTheme.RoundRect(track, 2.5f))
            using (SolidBrush b = new SolidBrush(UiTheme.Mix(BackColor, BuddyForm.TextSub, 0.22f)))
                g.FillPath(b, gp);
            if (kind != 0 && progress > 0f)
            {
                float w = Math.Max(5f, Width * progress);
                using (GraphicsPath gp = UiTheme.RoundRect(new RectangleF(0f, 60f, w, 5f), 2.5f))
                using (SolidBrush b = new SolidBrush(kind == 2 ? BuddyForm.Good : BuddyForm.Accent))
                    g.FillPath(b, gp);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { fEyebrow.Dispose(); fHeadline.Dispose(); fSub.Dispose(); }
            base.Dispose(disposing);
        }
    }

    // Rich, draw-only preview of a public set: metadata, quick stats and a scrollable track timeline.
    class SetPreviewPanel : Control
    {
        private readonly Font fMini = new Font("Microsoft YaHei UI", 7.75F, FontStyle.Bold);
        private readonly Font fTitle = new Font("Microsoft YaHei UI", 15.5F, FontStyle.Bold);
        private readonly Font fPill = new Font("Microsoft YaHei UI", 8.25F, FontStyle.Bold);
        private readonly Font fBody = new Font("Microsoft YaHei UI", 9F);
        private readonly Font fSmall = new Font("Microsoft YaHei UI", 8.25F);
        private readonly Font fStat = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
        private readonly Font fStatLabel = new Font("Microsoft YaHei UI", 7.5F);
        private readonly Font fRowTitle = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold);
        private readonly Font fRowSub = new Font("Microsoft YaHei UI", 8.25F);
        private readonly Font fBpm = new Font("Microsoft YaHei UI", 8.75F, FontStyle.Bold);
        private readonly Font fCut = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
        private readonly Font fEmptyIcon = new Font("Segoe UI Symbol", 26F, FontStyle.Bold);
        private CloudSetInfo set;
        private string message = "";
        private bool isError;
        private int scrollTop;
        private const int ListTop = 210;
        private const int RowH = 44;

        public SetPreviewPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = BuddyForm.Bg;
        }

        public void ApplyTheme() { BackColor = BuddyForm.Bg; Invalidate(); }
        public void SetSet(CloudSetInfo value) { set = value; message = ""; isError = false; scrollTop = 0; Invalidate(); }
        public void SetMessage(string value, bool error) { set = null; message = value ?? ""; isError = error; scrollTop = 0; Invalidate(); }

        private int VisibleRows() { return Math.Max(1, (Height - ListTop - 16) / RowH); }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (set == null) return;
            int max = Math.Max(0, set.Items.Count - VisibleRows());
            int next = Math.Max(0, Math.Min(max, scrollTop + (e.Delta < 0 ? 1 : -1)));
            if (next != scrollTop) { scrollTop = next; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool light = BuddyForm.TextMain.R < 100;
            Color errorColor = light ? Color.FromArgb(176, 55, 45) : Color.FromArgb(255, 128, 112);
            using (SolidBrush clear = new SolidBrush(BackColor)) g.FillRectangle(clear, ClientRectangle);
            RectangleF box = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath gp = UiTheme.RoundRect(box, 16f))
            using (SolidBrush fill = new SolidBrush(BuddyForm.CardBg)) g.FillPath(fill, gp);
            using (GraphicsPath gp = UiTheme.RoundRect(box, 16f))
            using (Pen line = new Pen(BuddyForm.Sep1Color, 1f)) g.DrawPath(line, gp);

            if (set == null)
            {
                int cx = Width / 2;
                RectangleF halo = new RectangleF(cx - 34f, 164f, 68f, 68f);
                using (SolidBrush hb = new SolidBrush(UiTheme.Mix(BuddyForm.CardBg, BuddyForm.Accent, light ? 0.11f : 0.15f))) g.FillEllipse(hb, halo);
                using (Pen hp = new Pen(UiTheme.Mix(BuddyForm.CardBg, BuddyForm.Accent, 0.35f), 1f)) g.DrawEllipse(hp, halo);
                TextRenderer.DrawText(g, "♫", fEmptyIcon, Rectangle.Round(halo), BuddyForm.Accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                string msg = message.Length > 0 ? message : Lang.S("选择一个公共 Set 查看曲目编排。", "Choose a public set to preview its tracklist.");
                Rectangle msgRect = new Rectangle(44, 250, Width - 88, 52);
                TextRenderer.DrawText(g, msg, fTitle, msgRect, isError ? errorColor : BuddyForm.TextMain,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                if (!isError)
                    TextRenderer.DrawText(g, Lang.S("这里会展示作者、风格、曲目顺序和计划切歌时间。", "Author, style, track order and planned cut times appear here."),
                        fBody, new Rectangle(44, 310, Width - 88, 28), BuddyForm.TextSub,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                return;
            }

            int pad = 24;
            int contentW = Width - pad * 2;
            // eyebrow + updated timestamp
            TextRenderer.DrawText(g, "PUBLIC SET", fMini, new Rectangle(pad, 22, 180, 16), BuddyForm.Accent,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            if (set.UpdatedAtUnix > 0)
            {
                string updated = Lang.S("更新于 ", "Updated ") + DateTimeOffset.FromUnixTimeSeconds(set.UpdatedAtUnix).LocalDateTime.ToString("yyyy-MM-dd HH:mm");
                TextRenderer.DrawText(g, updated, fSmall, new Rectangle(Width - pad - 220, 21, 220, 18), BuddyForm.TextSub,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }
            string title = string.IsNullOrEmpty(set.Title) ? Lang.S("未命名 Set", "Untitled Set") : set.Title;
            TextRenderer.DrawText(g, title, fTitle, new Rectangle(pad, 40, contentW, 34), BuddyForm.TextMain,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            // style pill + author
            int metaX = pad;
            if (!string.IsNullOrEmpty(set.Style))
            {
                string style = set.Style.Trim();
                Size sz = TextRenderer.MeasureText(g, style, fPill, new Size(150, 24), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                int pw = Math.Min(160, Math.Max(40, sz.Width + 20));
                Rectangle pill = new Rectangle(metaX, 80, pw, 24);
                using (GraphicsPath gp = UiTheme.RoundRect(new RectangleF(pill.X + 0.5f, pill.Y + 0.5f, pill.Width - 1f, pill.Height - 1f), 12f))
                using (SolidBrush b = new SolidBrush(UiTheme.Mix(BuddyForm.CardBg, BuddyForm.Accent, light ? 0.13f : 0.18f))) g.FillPath(b, gp);
                TextRenderer.DrawText(g, style, fPill, pill, BuddyForm.Accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                metaX += pw + 12;
            }
            string author = string.IsNullOrEmpty(set.AuthorName) ? Lang.S("匿名", "anonymous") : set.AuthorName;
            TextRenderer.DrawText(g, Lang.S("作者：", "by ") + author, fBody, new Rectangle(metaX, 80, Math.Max(20, Width - pad - metaX), 24), BuddyForm.TextSub,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            if (!string.IsNullOrEmpty(set.Description))
                TextRenderer.DrawText(g, set.Description, fBody, new Rectangle(pad, 110, contentW, 34), BuddyForm.TextSub,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            using (Pen sep = new Pen(BuddyForm.Sep1Color, 1f)) g.DrawLine(sep, pad, 152, Width - pad, 152);

            // quick stats
            double totalSec = 0, minBpm = 0, maxBpm = 0;
            foreach (SetItem it in set.Items)
            {
                totalSec += Math.Max(1, it.PlaySeconds);
                if (it.Bpm > 0)
                {
                    if (minBpm <= 0 || it.Bpm < minBpm) minBpm = it.Bpm;
                    if (it.Bpm > maxBpm) maxBpm = it.Bpm;
                }
            }
            int gap = 10;
            int tileW = (contentW - gap * 2) / 3;
            string[] values = { set.Items.Count.ToString(), totalSec > 0 ? BuddyData.FormatSec((long)Math.Round(totalSec)) : "--:--", minBpm > 0 ? (Math.Abs(maxBpm - minBpm) < 0.05 ? minBpm.ToString("0.#") : minBpm.ToString("0.#") + " - " + maxBpm.ToString("0.#")) : "--" };
            string[] labels = { Lang.S("曲目", "TRACKS"), Lang.S("总时长", "DURATION"), Lang.S("BPM 范围", "BPM RANGE") };
            Color tileFill = UiTheme.Mix(BuddyForm.CardBg, BuddyForm.CardHover, light ? 0.62f : 0.72f);
            for (int i = 0; i < 3; i++)
            {
                Rectangle tile = new Rectangle(pad + i * (tileW + gap), 164, tileW, 38);
                using (GraphicsPath gp = UiTheme.RoundRect(new RectangleF(tile.X + 0.5f, tile.Y + 0.5f, tile.Width - 1f, tile.Height - 1f), 10f))
                using (SolidBrush b = new SolidBrush(tileFill)) g.FillPath(b, gp);
                TextRenderer.DrawText(g, values[i], fStat, new Rectangle(tile.X + 12, tile.Y + 3, tile.Width - 24, 19), BuddyForm.TextMain,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, labels[i], fStatLabel, new Rectangle(tile.X + 12, tile.Y + 20, tile.Width - 24, 14), BuddyForm.TextSub,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            // track rows
            int visible = VisibleRows();
            int maxTop = Math.Max(0, set.Items.Count - visible);
            if (scrollTop > maxTop) scrollTop = maxTop;
            double cumulative = 0;
            for (int n = 0; n < set.Items.Count; n++)
            {
                SetItem it = set.Items[n];
                cumulative += Math.Max(1, it.PlaySeconds);
                if (n < scrollTop || n >= scrollTop + visible) continue;
                int y = ListTop + (n - scrollTop) * RowH;
                RectangleF idxBox = new RectangleF(pad + 0.5f, y + 7.5f, 28f, 28f);
                using (GraphicsPath gp = UiTheme.RoundRect(idxBox, 8f))
                using (SolidBrush b = new SolidBrush(UiTheme.Mix(BuddyForm.CardBg, BuddyForm.Accent, light ? 0.11f : 0.15f))) g.FillPath(b, gp);
                TextRenderer.DrawText(g, (n + 1).ToString(), fBpm, Rectangle.Round(idxBox), BuddyForm.Accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                int cutRight = Width - pad - 4;
                Rectangle cutRect = new Rectangle(cutRight - 76, y + 4, 76, 18);
                TextRenderer.DrawText(g, BuddyData.FormatSec((long)Math.Round(cumulative)), fCut, cutRect, BuddyForm.Accent,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, Lang.S("计划切歌", "CUT AT"), fStatLabel, new Rectangle(cutRect.X, y + 21, cutRect.Width, 15), BuddyForm.TextSub,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                int bpmRight = cutRect.X - 18;
                Rectangle bpmRect = new Rectangle(bpmRight - 112, y + 4, 112, 36);
                string bpmText = it.Bpm > 0 ? it.Bpm.ToString("0.#") + " BPM" : "-- BPM";
                if (!string.IsNullOrEmpty(it.Key)) bpmText += "  ·  " + it.Key;
                TextRenderer.DrawText(g, bpmText, fBpm, bpmRect, BuddyForm.TextSub,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                int textX = pad + 42;
                int textW = Math.Max(40, bpmRect.X - textX - 8);
                string trackTitle = string.IsNullOrEmpty(it.Title) ? Lang.S("未命名", "Untitled") : it.Title;
                TextRenderer.DrawText(g, trackTitle, fRowTitle, new Rectangle(textX, y + 3, textW, 19), BuddyForm.TextMain,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                string artist = string.IsNullOrEmpty(it.Artist) ? "" : it.Artist;
                TextRenderer.DrawText(g, artist, fRowSub, new Rectangle(textX, y + 22, textW, 17), BuddyForm.TextSub,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                if (n < scrollTop + visible - 1 && n < set.Items.Count - 1)
                    using (Pen sep = new Pen(UiTheme.Mix(BuddyForm.CardBg, BuddyForm.Sep1Color, 0.9f), 1f)) g.DrawLine(sep, textX, y + RowH - 1, Width - pad, y + RowH - 1);
            }
            if (set.Items.Count == 0)
                TextRenderer.DrawText(g, Lang.S("这个 Set 里还没有曲目。", "This set has no tracks yet."), fBody, new Rectangle(pad, ListTop + 20, contentW, 28), BuddyForm.TextSub,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            else if (set.Items.Count > visible)
            {
                int trackX = Width - 11;
                int trackTop = ListTop + 4;
                int trackH = visible * RowH - 8;
                using (GraphicsPath gp = UiTheme.RoundRect(new RectangleF(trackX, trackTop, 4f, trackH), 2f))
                using (SolidBrush b = new SolidBrush(UiTheme.Mix(BuddyForm.CardBg, BuddyForm.TextSub, 0.18f))) g.FillPath(b, gp);
                float thumbH = Math.Max(22f, trackH * (float)visible / set.Items.Count);
                float thumbY = trackTop + (trackH - thumbH) * ((float)scrollTop / Math.Max(1, maxTop));
                using (GraphicsPath gp = UiTheme.RoundRect(new RectangleF(trackX, thumbY, 4f, thumbH), 2f))
                using (SolidBrush b = new SolidBrush(UiTheme.Mix(BuddyForm.CardBg, BuddyForm.Accent, 0.72f))) g.FillPath(b, gp);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                fMini.Dispose(); fTitle.Dispose(); fPill.Dispose(); fBody.Dispose(); fSmall.Dispose();
                fStat.Dispose(); fStatLabel.Dispose(); fRowTitle.Dispose(); fRowSub.Dispose(); fBpm.Dispose(); fCut.Dispose(); fEmptyIcon.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    class TrackPickForm : Form
    {
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private readonly BuddyData data;
        private UiHero hero;
        private UiInput txtQuery;
        private UiListBox lstTracks;
        private UiCard cardResults;
        private Label lblSearch;
        private UiButton btnAdd, btnCancel;
        private List<Track> results = new List<Track>();
        public Track SelectedTrack;

        public TrackPickForm(BuddyData data)
        {
            this.data = data;
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(520, 548);
            BackColor = BuddyForm.Bg;
            ForeColor = BuddyForm.TextMain;
            Text = Lang.S("搜索歌曲", "Search tracks");
            Font = new Font("Microsoft YaHei UI", 9.5F);
            DoubleBuffered = true;

            hero = new UiHero();
            hero.Location = new Point(18, 16);
            hero.Size = new Size(484, 80);
            hero.Glyph = "♪";
            hero.Brand = "HOW 2 DJ · LIBRARY";
            hero.Title = Lang.S("搜索曲库添加歌曲", "Search your library");
            hero.Subtitle = Lang.S("按歌名、艺人或专辑查找，双击即可添加", "Search by title, artist or album, then double-click to add");
            hero.CloseClicked += delegate { DialogResult = DialogResult.Cancel; Close(); };
            hero.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left || hero.IsCloseHit(e.Location)) return;
                ReleaseCapture();
                SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
            };
            Controls.Add(hero);

            lblSearch = new Label();
            lblSearch.AutoSize = true;
            lblSearch.Font = new Font("Microsoft YaHei UI", 8.5F);
            lblSearch.ForeColor = BuddyForm.TextSub;
            lblSearch.BackColor = BuddyForm.Bg;
            lblSearch.Location = new Point(26, 112);
            lblSearch.Text = Lang.S("歌曲 / 艺人 / 专辑", "Title / artist / album");
            Controls.Add(lblSearch);

            txtQuery = new UiInput();
            txtQuery.Location = new Point(24, 134);
            txtQuery.Size = new Size(472, 40);
            txtQuery.Inner.Font = new Font("Microsoft YaHei UI", 10.5F);
            Controls.Add(txtQuery);
            txtQuery.Inner.TextChanged += delegate { UpdateResults(); };

            cardResults = new UiCard();
            cardResults.Location = new Point(24, 190);
            cardResults.Size = new Size(472, 278);
            cardResults.ShowHeader = false;
            Controls.Add(cardResults);

            lstTracks = new UiListBox();
            lstTracks.Location = new Point(10, 10);
            lstTracks.Size = new Size(452, 258);
            lstTracks.ItemHeight = 50;
            lstTracks.DoubleClick += delegate { AcceptSelected(); };
            cardResults.Controls.Add(lstTracks);

            btnAdd = new UiButton();
            btnAdd.Location = new Point(24, 488);
            btnAdd.Size = new Size(118, 38);
            btnAdd.Click += delegate { AcceptSelected(); };
            Controls.Add(btnAdd);

            btnCancel = new UiButton();
            btnCancel.Location = new Point(152, 488);
            btnCancel.Size = new Size(104, 38);
            btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(btnCancel);

            AcceptButton = btnAdd;
            CancelButton = btnCancel;

            hero.BackColor = BuddyForm.Bg;
            cardResults.ApplyTheme();
            lblSearch.ForeColor = BuddyForm.TextSub;
            txtQuery.ApplyTheme();
            lstTracks.ApplyTheme(BuddyForm.CardBg);
            btnAdd.ApplyTheme(true, false);
            btnCancel.ApplyTheme(false, false);
            ApplyText();

            Paint += delegate(object s, PaintEventArgs pe)
            {
                pe.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath gp = UiTheme.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 18f))
                using (Pen p = new Pen(BuddyForm.Sep1Color, 1f)) pe.Graphics.DrawPath(p, gp);
            };
            Shown += delegate { UpdateWindowRegion(); txtQuery.Inner.Focus(); };
            UpdateResults();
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

        private void ApplyText()
        {
            btnAdd.Text = Lang.S("添加", "Add");
            btnCancel.Text = Lang.S("取消", "Cancel");
        }

        private void UpdateResults()
        {
            results = data.Search(txtQuery.Text, 80);
            lstTracks.BeginUpdate();
            lstTracks.Items.Clear();
            foreach (Track t in results)
            {
                string sub = string.IsNullOrEmpty(t.Artist) ? t.Album ?? "" : t.Artist;
                if (!string.IsNullOrEmpty(t.Album) && !string.Equals(t.Album, sub, StringComparison.OrdinalIgnoreCase)) sub += " · " + t.Album;
                string badge = "";
                if (t.Bpm > 0) badge = t.Bpm.ToString("0.#") + " BPM";
                if (!string.IsNullOrEmpty(t.Key)) badge += (badge.Length > 0 ? " · " : "") + t.Key;
                lstTracks.Items.Add(new UiListItem(string.IsNullOrEmpty(t.Name) ? Lang.S("未命名", "Untitled") : t.Name, sub, badge, false));
            }
            if (results.Count == 0)
            {
                string title, subtitle;
                if (data.Library.Count == 0)
                {
                    title = Lang.S("曲库里还没有可搜索的歌曲", "No tracks available to search");
                    subtitle = Lang.S("请先确认曲库位置，或先让 Serato / Rekordbox 完成曲库读取。", "Check your library path and make sure Serato / Rekordbox finished loading.");
                }
                else if (string.IsNullOrWhiteSpace(txtQuery.Text))
                {
                    title = Lang.S("输入歌名、艺人或专辑开始搜索", "Start typing a title, artist or album");
                    subtitle = Lang.S("曲库已加载 " + data.Library.Count + " 首歌曲。", data.Library.Count + " tracks are ready to search.");
                }
                else
                {
                    title = Lang.S("没有找到匹配的歌曲", "No matching tracks");
                    subtitle = Lang.S("换个关键词试试，或检查拼写。", "Try another keyword or check the spelling.");
                }
                lstTracks.Items.Add(new UiListItem(title, subtitle, "", false));
            }
            else lstTracks.SelectedIndex = 0;
            lstTracks.EndUpdate();
            btnAdd.Enabled = results.Count > 0;
        }

        private void AcceptSelected()
        {
            int i = lstTracks.SelectedIndex;
            if (i < 0 || i >= results.Count) return;
            SelectedTrack = results[i];
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && AcceptButton == btnAdd) { AcceptButton = null; }
            base.Dispose(disposing);
        }
    }
}
