// Renders the settings pages, the update window, the tray menu and a pinned image to PNG files,
// in English and Chinese.
// Used by CI for review screenshots: LiteCap.exe --render-previews <dir>
// Uses default settings only; never reads or writes the user's settings.

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace LiteCap
{
    static class Screenshots
    {
        public static void Render(string dir)
        {
            Directory.CreateDirectory(dir);
            Native.EnableDpiAwareness();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string[] pageNames = { "hotkeys", "output", "general", "keys", "about" };
            foreach (string lang in new string[] { "en", "zh" })
            {
                L.Lang = lang;
                Settings s = new Settings();
                s.Lang = lang;
                using (Icon icon = Ui.AppIcon(32))
                using (SettingsForm f = new SettingsForm(s, false, icon, delegate { return new System.Collections.Generic.List<int>(); }, delegate { }, null))
                {
                    f.StartPosition = FormStartPosition.Manual;
                    f.Location = new Point(-10000, -10000);
                    f.ShowInTaskbar = false;
                    f.TopMost = false;
                    f.Show();
                    for (int i = 0; i < pageNames.Length; i++)
                    {
                        f.ShowPage(i);
                        Application.DoEvents();
                        Save(f, Path.Combine(dir, "settings-" + lang + "-" + pageNames[i] + ".png"));
                    }
                    f.Hide();
                }

                Updater.Preview(new Release { Version = "1.2.0", Page = Ui.RepoUrl + "/releases" });
                using (UpdateForm u = new UpdateForm())
                {
                    u.StartPosition = FormStartPosition.Manual;
                    u.Location = new Point(-10000, -10000);
                    u.ShowInTaskbar = false;
                    u.TopMost = false;
                    u.Show();
                    Application.DoEvents();
                    Save(u, Path.Combine(dir, "update-" + lang + ".png"));
                    u.Hide();
                }
                Updater.Preview(null);

                Attempt(dir, "tray-" + lang, delegate { RenderTrayMenu(Path.Combine(dir, "tray-" + lang + ".png"), s); });
                Attempt(dir, "pin-" + lang, delegate
                {
                    RenderPin(Path.Combine(dir, "settings-" + lang + "-output.png"), Path.Combine(dir, "pin-" + lang + ".png"));
                });
            }
        }

        // Menus and the pin need a real desktop; if one fails, keep the other screenshots and note why.
        static void Attempt(string dir, string name, MethodInvoker render)
        {
            try { render(); }
            catch (Exception ex) { File.WriteAllText(Path.Combine(dir, name + "-failed.txt"), ex.ToString()); }
        }

        // The tray menu with the Size limit submenu open and highlighted.
        static void RenderTrayMenu(string path, Settings s)
        {
            ToolStripMenuItem limit;
            using (ContextMenuStrip m = TrayApp.PreviewMenu(s, out limit))
            {
                m.Show(new Point(Ui.Px(40), Ui.Px(40)));
                Application.DoEvents();
                limit.Select();
                limit.ShowDropDown();
                Application.DoEvents();
                ToolStripDropDown dd = limit.DropDown;
                Compose(path, new Control[] { m, dd });
                dd.Close();
                m.Close();
            }
        }

        // A pinned image (part of a settings screenshot) with the mouse over it and its right-click menu open.
        static void RenderPin(string source, string path)
        {
            Bitmap img;
            using (Bitmap src = new Bitmap(source))
            {
                Rectangle part = new Rectangle(0, 0, Math.Min(src.Width, Ui.Px(460)), Math.Min(src.Height, Ui.Px(260)));
                img = src.Clone(part, src.PixelFormat);
            }
            using (PinForm pin = PinForm.Preview(img))
            {
                pin.Show();
                Application.DoEvents();
                ContextMenuStrip menu = pin.PreviewMenu;
                menu.Show(new Point(Ui.Px(40), Ui.Px(40)));
                Application.DoEvents();
                // Draw the menu where a right-click near the middle of the pin would put it.
                Rectangle p = new Rectangle(0, 0, pin.Width, pin.Height);
                Rectangle mb = new Rectangle(p.Width / 2, p.Height / 3, menu.Width, menu.Height);
                Rectangle all = Rectangle.Union(p, mb);
                int pad = Ui.Px(20);
                using (Bitmap canvas = new Bitmap(all.Width + pad * 2, all.Height + pad * 2))
                {
                    using (Graphics g = Graphics.FromImage(canvas))
                    {
                        g.Clear(Color.FromArgb(226, 232, 240));
                        DrawControl(g, pin, pad, pad);
                        DrawControl(g, menu, pad + mb.X, pad + mb.Y);
                    }
                    canvas.Save(path, ImageFormat.Png);
                }
                menu.Close();
                pin.Hide();
            }
        }

        // Draws the shown controls at their screen positions relative to each other, on a plain background.
        static void Compose(string path, Control[] parts)
        {
            Rectangle all = parts[0].Bounds;
            foreach (Control c in parts) all = Rectangle.Union(all, c.Bounds);
            int pad = Ui.Px(20);
            using (Bitmap canvas = new Bitmap(all.Width + pad * 2, all.Height + pad * 2))
            {
                using (Graphics g = Graphics.FromImage(canvas))
                {
                    g.Clear(Color.FromArgb(226, 232, 240));
                    foreach (Control c in parts) DrawControl(g, c, c.Left - all.X + pad, c.Top - all.Y + pad);
                }
                canvas.Save(path, ImageFormat.Png);
            }
        }

        static void DrawControl(Graphics g, Control c, int x, int y)
        {
            using (Bitmap b = new Bitmap(c.Width, c.Height))
            {
                c.DrawToBitmap(b, new Rectangle(0, 0, c.Width, c.Height));
                g.DrawImage(b, x, y);
            }
        }

        static void Save(Form f, string path)
        {
            using (Bitmap bmp = new Bitmap(f.ClientSize.Width, f.ClientSize.Height))
            {
                using (Bitmap full = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(full, new Rectangle(0, 0, f.Width, f.Height));
                    Point origin = f.PointToScreen(Point.Empty);
                    int dx = origin.X - f.Left, dy = origin.Y - f.Top;
                    using (Graphics g = Graphics.FromImage(bmp))
                        g.DrawImage(full, new Rectangle(0, 0, bmp.Width, bmp.Height),
                            new Rectangle(dx, dy, bmp.Width, bmp.Height), GraphicsUnit.Pixel);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }
    }
}
