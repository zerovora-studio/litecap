// "A new version of LiteCap is available": the versions, a link to what's new, and
// Update Now, which downloads and installs it here with a progress bar.
// Same layout as the Blinds update window (Zerovora Studio).

using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace LiteCap
{
    class UpdateForm : Form
    {
        const int W = 460, H = 210;
        readonly Label message, status;
        readonly LinkLabel notes;
        readonly ProgressLine progress;
        readonly FlatButton primary, later;
        readonly Bitmap logo;

        public UpdateForm()
        {
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = true;
            TopMost = true;   // the settings window is topmost too
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(Ui.Px(W), Ui.Px(H));
            BackColor = Ui.Page;
            Font = Ui.F(13, FontStyle.Regular);
            Icon = Ui.AppIcon(32);
            Text = L.T("update_window");
            KeyPreview = true;
            KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape && !Updater.Busy) Close(); };

            try { logo = Ui.Logo(Ui.Px(56)); } catch { logo = null; }
            if (logo != null)
                Controls.Add(new PictureBox
                {
                    Image = logo,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    BackColor = Ui.Page,
                    Location = new Point(Ui.Px(24), Ui.Px(24)),
                    Size = new Size(Ui.Px(56), Ui.Px(56)),
                });
            AddLabel(L.T("update_title"), 100, 22, W - 124, 26, Ui.F(16, FontStyle.Bold), Ui.Ink);
            message = AddLabel("", 100, 52, W - 124, 48, Ui.F(12.5f, FontStyle.Regular), Ui.InkSoft);

            notes = new LinkLabel
            {
                Text = L.T("update_notes"),
                Location = new Point(Ui.Px(100), Ui.Px(104)),
                Size = new Size(Ui.Px(200), Ui.Px(22)),
                Font = Ui.F(12.5f, FontStyle.Regular),
                BackColor = Ui.Page,
                LinkColor = Ui.Blue,
                ActiveLinkColor = Ui.BlueHover,
                VisitedLinkColor = Ui.Blue,
                LinkBehavior = LinkBehavior.HoverUnderline,
                UseMnemonic = false,
            };
            notes.LinkClicked += delegate
            {
                if (Updater.Latest != null) try { Process.Start(Updater.Latest.Page); } catch { }
            };
            Controls.Add(notes);

            progress = new ProgressLine { Location = new Point(Ui.Px(100), Ui.Px(108)), Size = new Size(Ui.Px(W - 124), Ui.Px(8)) };
            Controls.Add(progress);
            status = AddLabel("", 100, 122, W - 124, 22, Ui.F(12, FontStyle.Regular), Ui.InkSoft);

            later = new FlatButton(L.T("update_later"), false);
            later.Font = Ui.F(14, FontStyle.Bold);
            later.BackColor = Ui.Page;
            later.Bounds = new Rectangle(Ui.Px(W - 24 - 150 - 10 - 110), Ui.Px(H - 24 - 38), Ui.Px(110), Ui.Px(38));
            later.Click += delegate { if (!Updater.Busy) Close(); };
            Controls.Add(later);

            primary = new FlatButton(L.T("update_now"), true);
            primary.Font = Ui.F(14, FontStyle.Bold);
            primary.BackColor = Ui.Page;
            primary.Bounds = new Rectangle(Ui.Px(W - 24 - 150), Ui.Px(H - 24 - 38), Ui.Px(150), Ui.Px(38));
            primary.Click += delegate { PrimaryClicked(); };
            Controls.Add(primary);

            Updater.Changed += OnChanged;
            Sync();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.StyleCaption(Handle, false, Ui.Page, Ui.Border);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            primary.Focus();
        }

        void OnChanged(object sender, EventArgs e) { if (!IsDisposed) Sync(); }

        void Sync()
        {
            string version = Updater.Latest != null ? Updater.Latest.Version : "";
            message.Text = L.F("update_body", version, Ui.Version);
            bool busy = false, failed = false;
            switch (Updater.State)
            {
                case UpdateState.Downloading:
                    busy = true;
                    progress.Value = Updater.Progress;
                    status.Text = L.F("update_downloading", (int)Math.Round(Updater.Progress * 100));
                    break;
                case UpdateState.Installing:
                    busy = true;
                    progress.Value = 1;
                    status.Text = L.T("update_installing");
                    break;
                case UpdateState.InstallFailed:
                    failed = true;
                    status.Text = Updater.Error ?? "";
                    break;
            }
            progress.Visible = busy;
            notes.Visible = !busy && !failed;
            status.Visible = busy || failed;
            status.ForeColor = failed ? Ui.Danger : Ui.InkSoft;
            if (failed) status.Size = new Size(Ui.Px(W - 124), Ui.Px(40));
            primary.Text = L.T(failed ? "update_download_page" : "update_now");
            primary.Enabled = later.Enabled = !busy;
            primary.Invalidate();
        }

        void PrimaryClicked()
        {
            if (Updater.Busy) return;
            if (Updater.State == UpdateState.InstallFailed && Updater.Latest != null)
            {
                try { Process.Start(Updater.Latest.Page); } catch { }
                Close();
                return;
            }
            Updater.Install();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Not while the new version is being put in place.
            if (Updater.Busy && e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            Updater.Changed -= OnChanged;
            base.OnFormClosed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && logo != null) logo.Dispose();
            base.Dispose(disposing);
        }

        Label AddLabel(string text, int x, int y, int w, int h, Font font, Color color)
        {
            Label l = new Label
            {
                Text = text,
                Location = new Point(Ui.Px(x), Ui.Px(y)),
                Size = new Size(Ui.Px(w), Ui.Px(h)),
                Font = font,
                ForeColor = color,
                BackColor = Ui.Page,
                UseMnemonic = false,
            };
            Controls.Add(l);
            return l;
        }

        // A thin rounded progress bar in the accent colour.
        class ProgressLine : Control
        {
            double value;

            public ProgressLine()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                BackColor = Ui.Page;
            }

            public double Value
            {
                get { return value; }
                set { this.value = Math.Max(0, Math.Min(1, value)); Invalidate(); }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(BackColor);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                int r = Height / 2;
                Ui.FillRound(g, new Rectangle(0, 0, Width, Height), r, Ui.Divider);
                int w = (int)(Width * value);
                if (w >= Height) Ui.FillRound(g, new Rectangle(0, 0, w, Height), r, Ui.Blue);
            }
        }
    }
}
