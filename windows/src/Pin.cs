// Pinned image: a capture kept on top of other windows, at the spot it was taken from.
// Drag to move, mouse wheel or the bottom-right corner to resize, double-click or Esc to close.
// It only shows the pixels in memory: nothing is saved, copied or sent anywhere.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace LiteCap
{
    class PinForm : Form
    {
        static readonly List<PinForm> open = new List<PinForm>();

        const double MinScale = 0.1, MaxScale = 5.0;

        readonly Bitmap image;
        readonly ContextMenuStrip menu;
        readonly Font fTag;
        readonly Timer tagTimer = new Timer();
        double scale = 1.0;
        bool hover, showTag;

        // Mouse drag state: moving the window, or resizing it from the bottom-right corner.
        bool moving, resizing;
        Point dragStart;
        Rectangle boundsAtStart;

        public static void Open(Bitmap image, Point screenLocation)
        {
            PinForm f = new PinForm(image, screenLocation);
            open.Add(f);
            f.Show();
            f.Activate();
        }

        public static void CloseAll()
        {
            foreach (PinForm f in open.ToArray()) f.Close();
        }

        PinForm(Bitmap image, Point location)
        {
            this.image = image;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            TopMost = true;
            KeyPreview = true;
            BackColor = Ui.Surface;
            Text = L.T("app");
            Bounds = new Rectangle(location, image.Size);
            fTag = Ui.F(12, FontStyle.Bold);

            menu = new ContextMenuStrip();
            menu.Renderer = new MenuRenderer();
            menu.Font = Ui.F(13.5f, FontStyle.Regular);
            menu.BackColor = Ui.Surface;
            menu.ShowImageMargin = false;
            menu.Items.Add(Item(L.T("pin_actual"), delegate { Zoom(1.0 / scale, new Point(Width / 2, Height / 2)); }));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Item(L.T("pin_close"), delegate { Close(); }));
            menu.Items.Add(Item(L.T("pin_close_all"), delegate { CloseAll(); }));
            menu.Opening += delegate { menu.Items[3].Visible = open.Count > 1; };

            tagTimer.Interval = 900;
            tagTimer.Tick += delegate { tagTimer.Stop(); showTag = false; Invalidate(); };
        }

        // For CI screenshots only: a pin off screen, drawn as if the mouse were over it.
        public static PinForm Preview(Bitmap image)
        {
            PinForm f = new PinForm(image, new Point(-10000, -10000));
            f.TopMost = false;
            f.hover = true;
            f.showTag = true;
            return f;
        }

        public ContextMenuStrip PreviewMenu { get { return menu; } }

        static ToolStripMenuItem Item(string text, EventHandler onClick)
        {
            ToolStripMenuItem i = new ToolStripMenuItem(text);
            i.Padding = new Padding(0, Ui.Px(3), 0, Ui.Px(3));
            i.Click += onClick;
            return i;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x80 | 0x8;        // TOOLWINDOW (not in Alt+Tab) | TOPMOST
                cp.ClassStyle |= 0x20000;        // CS_DROPSHADOW
                return cp;
            }
        }

        // ---------------- geometry ----------------

        Rectangle CloseBox
        {
            get
            {
                int s = Ui.Px(22), m = Ui.Px(6);
                return new Rectangle(Width - s - m, m, s, s);
            }
        }

        Rectangle Grip
        {
            get
            {
                int s = Ui.Px(16);
                return new Rectangle(Width - s, Height - s, s, s);
            }
        }

        // Smallest scale allowed: keeps the short side at least 24 px without going above 100%,
        // so one shared scale sizes both sides and the image is never stretched.
        double Floor
        {
            get
            {
                double fit = Ui.Px(24) / (double)Math.Max(1, Math.Min(image.Width, image.Height));
                return Math.Max(MinScale, Math.Min(1.0, fit));
            }
        }

        // Resizes around `anchor` (client coordinates), keeping the image's aspect ratio.
        void Zoom(double factor, Point anchor)
        {
            double next = Math.Max(Floor, Math.Min(MaxScale, scale * factor));
            if (Math.Abs(next - scale) < 0.0001) return;
            ApplyScale(next, anchor);
        }

        void ApplyScale(double next, Point anchor)
        {
            int w = Math.Max(1, (int)Math.Round(image.Width * next));
            int h = Math.Max(1, (int)Math.Round(image.Height * next));
            double fx = Width > 0 ? (double)anchor.X / Width : 0.5, fy = Height > 0 ? (double)anchor.Y / Height : 0.5;
            Point screenAnchor = PointToScreen(anchor);
            scale = next;
            Bounds = new Rectangle((int)Math.Round(screenAnchor.X - fx * w), (int)Math.Round(screenAnchor.Y - fy * h), w, h);
            showTag = true;
            tagTimer.Stop();
            tagTimer.Start();
            Invalidate();
        }

        // ---------------- input ----------------

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Zoom(e.Delta > 0 ? 1.1 : 1 / 1.1, e.Location);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (CloseBox.Contains(e.Location)) { Close(); return; }
            dragStart = Cursor.Position;
            boundsAtStart = Bounds;
            if (Grip.Contains(e.Location)) resizing = true; else moving = true;
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Point now = Cursor.Position;
            int dx = now.X - dragStart.X, dy = now.Y - dragStart.Y;
            if (moving)
            {
                Location = new Point(boundsAtStart.X + dx, boundsAtStart.Y + dy);
            }
            else if (resizing)
            {
                // Follow whichever direction moved more, so the corner tracks the cursor.
                double sx = (double)(boundsAtStart.Width + dx) / image.Width;
                double sy = (double)(boundsAtStart.Height + dy) / image.Height;
                double next = Math.Max(Floor, Math.Min(MaxScale, Math.Max(sx, sy)));
                if (Math.Abs(next - scale) > 0.0001) ApplyScale(next, Point.Empty);
            }
            else
            {
                Cursor want = CloseBox.Contains(e.Location) ? Cursors.Hand
                    : Grip.Contains(e.Location) ? Cursors.SizeNWSE : Cursors.SizeAll;
                if (Cursor != want) Cursor = want;
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            moving = resizing = false;
            Capture = false;
            if (e.Button == MouseButtons.Right) menu.Show(this, e.Location);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left && !CloseBox.Contains(e.Location)) Close();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (ClientRectangle.Contains(PointToClient(Cursor.Position))) return;
            hover = false;
            Invalidate();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys k = keyData & Keys.KeyCode;
            if (k == Keys.Escape) { Close(); return true; }
            if (k == Keys.Oemplus || k == Keys.Add) { Zoom(1.1, new Point(Width / 2, Height / 2)); return true; }
            if (k == Keys.OemMinus || k == Keys.Subtract) { Zoom(1 / 1.1, new Point(Width / 2, Height / 2)); return true; }
            if (k == Keys.D0 || k == Keys.NumPad0) { Zoom(1.0 / scale, new Point(Width / 2, Height / 2)); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ---------------- painting ----------------

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.InterpolationMode = Math.Abs(scale - 1) < 0.0001 ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(image, new Rectangle(0, 0, Width, Height));
            g.PixelOffsetMode = PixelOffsetMode.Default;

            // A thin accent frame tells the pinned image apart from the screen behind it.
            using (Pen p = new Pen(Color.FromArgb(hover ? 230 : 150, Ui.Blue))) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (hover && Width >= Ui.Px(48) && Height >= Ui.Px(40))
            {
                Rectangle c = CloseBox;
                using (SolidBrush b = new SolidBrush(Color.FromArgb(200, Ui.Bg))) g.FillEllipse(b, c);
                Icons.Draw(g, "Cancel", c, Color.White);

                Rectangle gr = Grip;
                using (Pen gp = new Pen(Color.FromArgb(200, Ui.Blue), Math.Max(1, Ui.Px(1.5f))))
                {
                    g.DrawLine(gp, gr.Right - Ui.Px(4), gr.Top + Ui.Px(5), gr.Left + Ui.Px(5), gr.Bottom - Ui.Px(4));
                    g.DrawLine(gp, gr.Right - Ui.Px(4), gr.Top + Ui.Px(10), gr.Left + Ui.Px(10), gr.Bottom - Ui.Px(4));
                }
            }

            if (showTag)
            {
                string t = (int)Math.Round(scale * 100) + "%";
                Size ts = TextRenderer.MeasureText(t, fTag);
                Rectangle r = new Rectangle(Ui.Px(6), Ui.Px(6), ts.Width + Ui.Px(12), ts.Height + Ui.Px(4));
                Ui.FillRound(g, r, Ui.Px(6), Color.FromArgb(220, Ui.Bg));
                TextRenderer.DrawText(g, t, fTag, r, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            open.Remove(this);
            base.OnFormClosed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                open.Remove(this);
                tagTimer.Dispose();
                menu.Dispose();
                fTag.Dispose();
                image.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
