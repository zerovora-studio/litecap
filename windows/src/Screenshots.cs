// Renders the settings pages and the update window to PNG files, in English and Chinese.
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
