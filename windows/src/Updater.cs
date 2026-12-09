using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;

namespace LiteCap
{
    class Release
    {
        public string Version;
        public string Page;
        public string Asset;   // null when the release has no LiteCap.exe
        public string Digest;  // "sha256:<hex>", when GitHub publishes one
    }

    enum UpdateState { Idle, Checking, UpToDate, Failed, Available, Downloading, Installing, InstallFailed }

    /// <summary>
    /// Update check and one-click update. LiteCap asks GitHub for the latest release when the PC
    /// is online: at start, whenever the network comes back, and then every few hours. Nothing
    /// is sent but the request itself. "Update Now" downloads LiteCap.exe, checks it against the
    /// SHA-256 GitHub publishes for it, swaps it in for this exe and starts it again.
    /// </summary>
    static class Updater
    {
        const string Api = "https://api.github.com/repos/zerovora-studio/litecap/releases/latest";
        const string AssetName = "LiteCap.exe";
        static readonly TimeSpan Interval = TimeSpan.FromHours(6);

        public static UpdateState State = UpdateState.Idle;
        public static Release Latest;
        public static double Progress;
        public static string Error;
        /// <summary>Raised on the UI thread whenever the state changes.</summary>
        public static event EventHandler Changed;
        /// <summary>Raised when an automatic check finds a version the user hasn't been told about.</summary>
        public static event EventHandler Found;
        /// <summary>Whether to check by itself; read from the saved settings.</summary>
        public static Func<bool> Automatic = delegate { return true; };
        /// <summary>Called to quit LiteCap once the new exe is in place.</summary>
        public static Action Quit;

        static SynchronizationContext ui;
        static System.Windows.Forms.Timer timer;
        static bool online;

        public static bool Busy
        {
            get { return State == UpdateState.Checking || State == UpdateState.Downloading || State == UpdateState.Installing; }
        }

        static void Set(UpdateState s)
        {
            State = s;
            var h = Changed;
            if (h != null) h(null, EventArgs.Empty);
        }

        static void OnUi(Action a)
        {
            if (ui != null) ui.Post(delegate { a(); }, null); else a();
        }

        // ------------------------------------------------------------------ Checking

        /// <summary>Starts the automatic checks. Call on the UI thread.</summary>
        public static void Start()
        {
            ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
            try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch { } // TLS 1.2
            try { online = NetworkInterface.GetIsNetworkAvailable(); } catch { online = true; }
            NetworkChange.NetworkAvailabilityChanged += delegate(object s, NetworkAvailabilityEventArgs e)
            {
                OnUi(delegate
                {
                    bool was = online;
                    online = e.IsAvailable;
                    // Give the connection a moment to settle before asking.
                    if (online && !was) Later(5000, CheckIfDue);
                });
            };
            timer = new System.Windows.Forms.Timer { Interval = 3600 * 1000 };
            timer.Tick += delegate { CheckIfDue(); };
            timer.Start();
            Later(8000, CheckIfDue);
        }

        static void Later(int ms, Action a)
        {
            var t = new System.Windows.Forms.Timer { Interval = ms };
            t.Tick += delegate { t.Dispose(); a(); };
            t.Start();
        }

        static void CheckIfDue()
        {
            if (!Automatic() || !online || Busy) return;
            DateTime last = LastCheck;
            if (last != DateTime.MinValue && DateTime.UtcNow - last < Interval) return;
            Check(false);
        }

        static string Dir
        {
            get
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LiteCap");
                try { Directory.CreateDirectory(d); } catch { }
                return d;
            }
        }

        static string StampFile { get { return Path.Combine(Dir, "update-check.txt"); } }

        /// <summary>When the last successful check was, kept in the settings folder.</summary>
        static DateTime LastCheck
        {
            get
            {
                try
                {
                    long ticks;
                    if (long.TryParse(File.ReadAllText(StampFile).Trim(), out ticks)) return new DateTime(ticks, DateTimeKind.Utc);
                }
                catch { }
                return DateTime.MinValue;
            }
            set { try { File.WriteAllText(StampFile, value.Ticks.ToString()); } catch { } }
        }

        static string AnnouncedFile { get { return Path.Combine(Dir, "update-announced.txt"); } }

        static WebClient NewClient()
        {
            var c = new WebClient();
            c.Headers[HttpRequestHeader.UserAgent] = "LiteCap/" + Ui.Version + " (Windows)";
            return c;
        }

        /// <summary>Asks GitHub for the latest release. A manual check always runs and shows its result.</summary>
        public static void Check(bool manual)
        {
            if (Busy) return;
            if (manual) Set(UpdateState.Checking);
            var client = NewClient();
            client.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json";
            client.Encoding = System.Text.Encoding.UTF8;
            client.DownloadStringCompleted += delegate(object s, DownloadStringCompletedEventArgs e)
            {
                client.Dispose();
                Release r = null;
                if (e.Error == null && !e.Cancelled)
                    try { r = Parse(e.Result); } catch { r = null; }
                OnUi(delegate { FinishCheck(r, manual); });
            };
            try { client.DownloadStringAsync(new Uri(Api)); }
            catch { client.Dispose(); if (manual) Set(UpdateState.Failed); }
        }

        static void FinishCheck(Release r, bool manual)
        {
            if (r == null)
            {
                if (manual) Set(UpdateState.Failed);
                return;
            }
            LastCheck = DateTime.UtcNow;
            if (IsNewer(r.Version, Ui.Version))
            {
                Latest = r;
                Set(UpdateState.Available);
                string announced = "";
                try { announced = File.ReadAllText(AnnouncedFile).Trim(); } catch { }
                if (!manual && announced != r.Version)
                {
                    try { File.WriteAllText(AnnouncedFile, r.Version); } catch { }
                    var h = Found;
                    if (h != null) h(null, EventArgs.Empty);
                }
            }
            else
            {
                Latest = null;
                Set(manual ? UpdateState.UpToDate : UpdateState.Idle);
            }
        }

        static Release Parse(string json)
        {
            var root = new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(json) as Dictionary<string, object>;
            if (root == null) return null;
            string tag = root.ContainsKey("tag_name") ? root["tag_name"] as string : null;
            string page = root.ContainsKey("html_url") ? root["html_url"] as string : null;
            if (string.IsNullOrEmpty(tag) || string.IsNullOrEmpty(page)) return null;
            if (IsTrue(root, "draft") || IsTrue(root, "prerelease")) return null;
            var r = new Release { Version = tag.TrimStart('v', 'V'), Page = page };
            var assets = root.ContainsKey("assets") ? root["assets"] as IEnumerable : null;
            if (assets != null)
                foreach (var o in assets)
                {
                    var a = o as Dictionary<string, object>;
                    if (a == null || !a.ContainsKey("name") || (a["name"] as string) != AssetName) continue;
                    r.Asset = a.ContainsKey("browser_download_url") ? a["browser_download_url"] as string : null;
                    r.Digest = a.ContainsKey("digest") ? a["digest"] as string : null;
                }
            return r;
        }

        static bool IsTrue(Dictionary<string, object> d, string key)
        {
            return d.ContainsKey(key) && d[key] is bool && (bool)d[key];
        }

        /// <summary>Compares dotted version numbers: 1.10.0 is newer than 1.9.2.</summary>
        public static bool IsNewer(string a, string b)
        {
            int[] pa = Parts(a), pb = Parts(b);
            for (int i = 0; i < Math.Max(pa.Length, pb.Length); i++)
            {
                int x = i < pa.Length ? pa[i] : 0, y = i < pb.Length ? pb[i] : 0;
                if (x != y) return x > y;
            }
            return false;
        }

        static int[] Parts(string v)
        {
            var list = new List<int>();
            foreach (var p in (v ?? "").Split('.'))
            {
                int n = 0, i = 0;
                while (i < p.Length && char.IsDigit(p[i])) n = n * 10 + (p[i++] - '0');
                list.Add(n);
            }
            return list.ToArray();
        }

        /// <summary>Shows `r` as available without asking GitHub; for screenshots.</summary>
        public static void Preview(Release r)
        {
            Latest = r;
            Set(r != null ? UpdateState.Available : UpdateState.Idle);
        }

        // ------------------------------------------------------------------ Installing

        /// <summary>Downloads and installs the latest release, then starts it.</summary>
        public static void Install()
        {
            var r = Latest;
            if (r == null || Busy) return;
            if (string.IsNullOrEmpty(r.Asset))
            {
                try { Process.Start(r.Page); } catch { }
                return;
            }
            string work = Path.Combine(Path.GetTempPath(), "LiteCap-update-" + Guid.NewGuid().ToString("N"));
            string file = Path.Combine(work, AssetName);
            try { Directory.CreateDirectory(work); } catch { Fail(L.T("update_err_download")); return; }

            Progress = 0;
            Set(UpdateState.Downloading);
            var client = NewClient();
            client.DownloadProgressChanged += delegate(object s, DownloadProgressChangedEventArgs e)
            {
                OnUi(delegate
                {
                    if (State != UpdateState.Downloading) return;
                    Progress = e.TotalBytesToReceive > 0 ? (double)e.BytesReceived / e.TotalBytesToReceive : 0;
                    Set(UpdateState.Downloading);
                });
            };
            client.DownloadFileCompleted += delegate(object s, System.ComponentModel.AsyncCompletedEventArgs e)
            {
                client.Dispose();
                OnUi(delegate
                {
                    if (e.Error != null || e.Cancelled) { Fail(L.T("update_err_download")); return; }
                    Set(UpdateState.Installing);
                    ThreadPool.QueueUserWorkItem(delegate { InstallDownloaded(file, r); });
                });
            };
            try { client.DownloadFileAsync(new Uri(r.Asset), file); }
            catch { client.Dispose(); Fail(L.T("update_err_download")); }
        }

        static void Fail(string message)
        {
            Error = message;
            Set(UpdateState.InstallFailed);
        }

        /// <summary>Runs on a worker thread: verify, swap the exe, start the new one.</summary>
        static void InstallDownloaded(string file, Release r)
        {
            // 1. The file must be the one GitHub lists for this release, and that version.
            if (!string.IsNullOrEmpty(r.Digest) && r.Digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
            {
                string hex;
                try
                {
                    using (var sha = SHA256.Create())
                    using (var fs = File.OpenRead(file))
                        hex = BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "");
                }
                catch { OnUi(delegate { Fail(L.T("update_err_download")); }); return; }
                if (!string.Equals(hex, r.Digest.Substring(7), StringComparison.OrdinalIgnoreCase))
                {
                    OnUi(delegate { Fail(L.T("update_err_verify")); });
                    return;
                }
            }
            try
            {
                var info = FileVersionInfo.GetVersionInfo(file);
                if (info.ProductName != "LiteCap" || IsNewer(info.FileVersion, r.Version) || IsNewer(r.Version, info.FileVersion))
                {
                    OnUi(delegate { Fail(L.T("update_err_verify")); });
                    return;
                }
            }
            catch { OnUi(delegate { Fail(L.T("update_err_verify")); }); return; }

            // 2. A running exe can be renamed, so move this one aside and put the new one in its place.
            string exe = Application.ExecutablePath;
            string fresh = exe + ".new", old = exe + ".old";
            try
            {
                File.Copy(file, fresh, true);
                if (File.Exists(old)) File.Delete(old);
                File.Move(exe, old);
                try { File.Move(fresh, exe); }
                catch { File.Move(old, exe); throw; }
            }
            catch
            {
                try { if (File.Exists(fresh)) File.Delete(fresh); } catch { }
                // No permission here (for example under Program Files): show the downloaded file instead.
                OnUi(delegate
                {
                    Fail(L.T("update_err_replace"));
                    try { Process.Start("explorer.exe", "/select,\"" + file + "\""); } catch { }
                });
                return;
            }

            // 3. Start the new exe; it waits for this one to quit, then tidies up.
            OnUi(delegate
            {
                try
                {
                    Process.Start(new ProcessStartInfo(exe, "--after-update " + Process.GetCurrentProcess().Id)
                    {
                        UseShellExecute = false,
                        WorkingDirectory = Path.GetDirectoryName(exe),
                    });
                }
                catch
                {
                    Fail(L.T("update_err_replace"));
                    return;
                }
                if (Quit != null) Quit();
            });
            try { Directory.Delete(Path.GetDirectoryName(file), true); } catch { }
        }

        /// <summary>
        /// Called first thing by a freshly updated exe: waits for the old copy to quit, then
        /// removes it. Also clears a leftover from an earlier update.
        /// </summary>
        public static void AfterUpdate(string[] args)
        {
            if (args.Length >= 2 && args[0] == "--after-update")
            {
                int pid;
                if (int.TryParse(args[1], out pid))
                    try { using (var p = Process.GetProcessById(pid)) p.WaitForExit(15000); } catch { }
            }
            string old = Application.ExecutablePath + ".old";
            for (int i = 0; i < 10 && File.Exists(old); i++)
            {
                try { File.Delete(old); } catch { Thread.Sleep(200); }
            }
        }
    }
}
