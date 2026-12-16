namespace NotifyVice.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;

    // Updating NotifyVice: the answer from GitHub, the gate, the way to GitHub, the check of a download, the steps of the
    // update window and the helper.
    public static class UpdateTests
    {
        sealed class RecordedUpdate : IUpdateProgress
        {
            public readonly List<string> Log = new List<string>();
            public readonly Queue<UpdateChoice> Choices = new Queue<UpdateChoice>();
            public string LastMessage, LastLog;
            public void Step(UpdateStep step, string text) { Log.Add(step.ToString()); }
            public UpdateChoice Failed(string message, string logPath)
            {
                Log.Add("Failed");
                LastMessage = message;
                LastLog = logPath;
                return Choices.Count > 0 ? Choices.Dequeue() : UpdateChoice.Close;
            }
            public void Finish() { Log.Add("Finish"); }
            public string Steps() { return string.Join(",", Log.ToArray()); }
        }

        static void Check(bool ok, string what)
        {
            T.Check(ok, what);
        }

        static UpdateJob Job(bool msi, string file)
        {
            return new UpdateJob(new string[] { "--apply-update", msi ? "msi:" + new string('a', 64) : "exe", file, @"C:\Program Files\NotifyVice\NotifyVice.exe", "4242", "--demo" });
        }

        public static void Run()
        {
            UpdateAnswerFromGitHub();
            UpdateGateReasons();
            UpdateDownloadHosts();
            UpdateStepsAndJob();
            UpdateCheckOfDownload();
            BusyBlocksInstall();
        }

        static void UpdateAnswerFromGitHub()
        {
            string repo = "https://github.com/Baldissera88/NotifyVice/releases/download/v99.0.0/";
            string json = "{\"tag_name\":\"v99.0.0\",\"prerelease\":false,\"assets\":[{\"browser_download_url\":\"" + repo + "NotifyVice.msi\"},{\"browser_download_url\":\"" + repo + "NotifyVice.exe\"},{\"browser_download_url\":\"" + repo + "SHA256SUMS.txt\"}],\"body\":\"Fixed.\"}";
            UpdateInfo r = new UpdateInfo();
            Updates.Parse(json, r);
            Check(r.Newer && r.MsiUrl == repo + "NotifyVice.msi" && r.ExeUrl == repo + "NotifyVice.exe" && r.SumsUrl == repo + "SHA256SUMS.txt" && r.CanInstallWith(true) && r.CanInstallWith(false), "a release with its files can be installed from an MSI install and from a copy");
            UpdateInfo noMsi = new UpdateInfo();
            Updates.Parse(json.Replace("NotifyVice.msi", "Other.msi"), noMsi);
            Check(!noMsi.CanInstallWith(true) && noMsi.CanInstallWith(false), "an MSI install needs the MSI, a copy needs the exe");
            UpdateInfo pre = new UpdateInfo();
            Updates.Parse("{\"tag_name\":\"v99.0.0-beta\",\"prerelease\":true}", pre);
            Check(pre.Prerelease && !pre.Newer, "a pre-release is not offered");
            UpdateInfo dash = new UpdateInfo();
            Updates.Parse("{\"tag_name\":\"v99.0.0-rc1\"}", dash);
            Check(!dash.Newer, "a tag with a suffix is not offered");
            UpdateInfo tricky = new UpdateInfo();
            Updates.Parse(json.Replace("v99.0.0/NotifyVice.msi", "../x/NotifyVice.msi").Replace("v99.0.0/NotifyVice.exe", "v%2e/NotifyVice.exe"), tricky);
            Check(tricky.MsiUrl == null && tricky.ExeUrl == null, "an address with a path in the tag is not taken");
            UpdateInfo other = new UpdateInfo();
            Updates.Parse(json.Replace("Baldissera88/NotifyVice", "Someone/NotifyVice"), other);
            Check(other.MsiUrl == null && other.SumsUrl == null, "files of another repository are not taken");

            Func<string> gate = Updates.Gate;
            Func<string, string> fetch = Updates.Fetch;
            bool ro = Prefs.ReadOnly;
            Prefs.ReadOnly = true;
            try
            {
                Updates.Gate = delegate { return null; };
                Updates.Fetch = delegate (string url) { return url == Updates.ApiUrl ? json : null; };
                UpdateInfo c = Updates.Check();
                Check(c.Error == null && c.Newer && c.Latest == "99.0.0", "the check asks the release address and reads the answer");
                Updates.Fetch = delegate { throw new System.Net.WebException("offline"); };
                Check(Updates.Check().Error == "GitHub could not be reached.", "no answer from GitHub is said in one line");
                Updates.Gate = delegate { return "No update check in Windows PE."; };
                Check(Updates.Check().Error == "No update check in Windows PE.", "a blocked check does not ask GitHub");
            }
            finally
            {
                Updates.Gate = gate;
                Updates.Fetch = fetch;
                Prefs.ReadOnly = ro;
            }

            Check(Updates.NotInstalled(null, "2.2.0") == null && Updates.NotInstalled("", "2.2.0") == null, "nothing is said when no install was started");
            Check(Updates.NotInstalled("2.3.0", "2.3.0") == null && Updates.NotInstalled("2.3.0", "2.4.0") == null, "nothing is said when the version is the one installed or newer");
            string still = Updates.NotInstalled("2.3.0", "2.2.0");
            Check(still != null && still.Contains("2.3.0") && still.Contains("still NotifyVice 2.2.0") && still.Contains("older version"), "an install that did not change the version says so with the likely cause");

            UpdateContext ctx = new UpdateContext();
            Check(UpdateGate.InstallReason(ctx) == UpdateGate.NoWindow, "nothing is installed until the window says so");
            ctx.Window = true;
            Check(UpdateGate.InstallReason(ctx) == null, "a normal window may install");
            ctx.Screenshot = true;
            Check(UpdateGate.InstallReason(ctx) == null, "a screenshot run does not matter for an install that is asked for");
            ctx.TaskSequence = true;
            Check(UpdateGate.InstallReason(ctx) != null && UpdateGate.InstallReason(ctx).StartsWith("It is not installed", StringComparison.Ordinal), "no install while a task sequence runs, in the words of an install");
        }

        static void UpdateDownloadHosts()
        {
            Check(Updates.AllowedUrl("https://api.github.com/repos/Baldissera88/NotifyVice/releases/latest") && Updates.AllowedUrl("https://github.com/Baldissera88/NotifyVice/releases/download/v1.0.0/NotifyVice.msi") && Updates.AllowedUrl("https://objects.githubusercontent.com/x"), "GitHub's own hosts are allowed");
            Check(!Updates.AllowedUrl("http://github.com/x") && !Updates.AllowedUrl("https://github.com.evil.example/x") && !Updates.AllowedUrl("https://evilgithub.com/x") && !Updates.AllowedUrl("https://user@github.com/x") && !Updates.AllowedUrl("https://github.com:8443/x") && !Updates.AllowedUrl("https://127.0.0.1/x") && !Updates.AllowedUrl("") && !Updates.AllowedUrl(null) && !Updates.AllowedUrl("file:///c:/x"), "other hosts, http, ports, user names and addresses are not");
            Check(Updates.NextUrl("https://github.com/a/b", "https://objects.githubusercontent.com/f") == "https://objects.githubusercontent.com/f" && Updates.NextUrl("https://github.com/a/b", "/c/d") == "https://github.com/c/d", "a redirect to GitHub's storage or a path on the same host is followed");
            bool refused = false;
            try { Updates.NextUrl("https://github.com/a/b", "https://downloads.example.com/f"); } catch (System.Net.WebException) { refused = true; }
            Check(refused, "a redirect to another host stops the download");
            refused = false;
            try { Updates.NextUrl("https://github.com/a/b", null); } catch (System.Net.WebException) { refused = true; }
            Check(refused, "a redirect without an address stops the download");
            Check(Updates.ReadText(new MemoryStream(Encoding.UTF8.GetBytes("abc")), 10) == "abc", "a small reply is read");
            refused = false;
            try { Updates.ReadText(new MemoryStream(new byte[20]), 10); } catch (IOException) { refused = true; }
            Check(refused, "a reply larger than the limit is refused");
        }

        // Reads a command line the way Windows does: spaces split, quotes group, and a backslash before a quote is an escape.
        static string[] SplitArgs(string line)
        {
            List<string> list = new List<string>();
            StringBuilder cur = new StringBuilder();
            bool quoted = false, any = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '\\')
                {
                    int n = 0;
                    while (i < line.Length && line[i] == '\\') { n++; i++; }
                    if (i < line.Length && line[i] == '"') { cur.Append('\\', n / 2); if (n % 2 == 1) cur.Append('"'); else quoted = !quoted; any = true; }
                    else { cur.Append('\\', n); i--; any = true; }
                    continue;
                }
                if (c == '"') { quoted = !quoted; any = true; continue; }
                if (c == ' ' && !quoted)
                {
                    if (any) list.Add(cur.ToString());
                    cur.Length = 0;
                    any = false;
                    continue;
                }
                cur.Append(c);
                any = true;
            }
            if (any) list.Add(cur.ToString());
            return list.ToArray();
        }

        static void UpdateGateReasons()
        {
            MemoryRegistry reg = new MemoryRegistry();
            UpdateContext c = new UpdateContext();
            UpdateGate.ReadDevice(c, reg, "alex", false, false);
            c.Window = true;
            Check(UpdateGate.Reason(c) == null && UpdateGate.InstallReason(c) == null, "an ordinary device may check and install");
            Check(UpdateGate.Reason(null) == UpdateGate.NoWindow, "no check without the window");

            UpdateContext sys = new UpdateContext();
            UpdateGate.ReadDevice(sys, reg, "alex", true, false);
            sys.Window = true;
            Check(sys.System && UpdateGate.Reason(sys).Contains("SYSTEM") && UpdateGate.InstallReason(sys) != null, "no update as SYSTEM");

            MemoryRegistry pe = new MemoryRegistry();
            pe.Set(@"HKLM\SYSTEM\CurrentControlSet\Control\MiniNT", "x", "1");
            UpdateContext pc = new UpdateContext();
            UpdateGate.ReadDevice(pc, pe, "alex", false, false);
            pc.Window = true;
            Check(pc.WinPE && UpdateGate.Reason(pc).Contains("Windows PE"), "no update in Windows PE");

            MemoryRegistry setup = new MemoryRegistry();
            setup.Set(@"HKLM\SYSTEM\Setup", "OOBEInProgress", "1");
            UpdateContext oc = new UpdateContext();
            UpdateGateReadWithSetup(oc, setup);
            Check(oc.Oobe && UpdateGate.Reason(oc).Contains("Enrollment Status Page"), "no update during Windows setup or the ESP");
            UpdateContext du = new UpdateContext();
            UpdateGate.ReadDevice(du, reg, "defaultuser0", false, false);
            du.Window = true;
            Check(du.Oobe && UpdateGate.Reason(du) != null, "no update for defaultuser0");

            UpdateContext ts = new UpdateContext();
            UpdateGate.ReadDevice(ts, reg, "alex", false, true);
            ts.Window = true;
            Check(ts.TaskSequence && UpdateGate.Reason(ts).Contains("task sequence"), "no update while a task sequence runs");

            MemoryRegistry pol = new MemoryRegistry();
            pol.Set(NotifyPolicy.Key, "DisableUpdateCheck", "1");
            UpdateContext pcx = new UpdateContext();
            UpdateGate.ReadDevice(pcx, pol, "alex", false, false);
            pcx.Window = true;
            Check(pcx.Policy && UpdateGate.BlockedByPolicy(pol) && UpdateGate.Reason(pcx).Contains("DisableUpdateCheck") && !UpdateGate.BlockedByPolicy(reg), "the policy DisableUpdateCheck turns the check off");

            UpdateContext shot = new UpdateContext();
            shot.Window = true;
            shot.Screenshot = true;
            Check(UpdateGate.Reason(shot).Contains("screenshot") && UpdateGate.InstallReason(shot) == null, "no check during a screenshot run");
            Check(UpdateGate.PolicyKey == @"HKLM\SOFTWARE\Policies\NotifyVice" && UpdateGate.PolicyValue == "DisableUpdateCheck", "the policy is under NotifyVice");
        }

        static void UpdateGateReadWithSetup(UpdateContext c, IRegSource reg)
        {
            UpdateGate.ReadDevice(c, reg, "alex", false, false);
            c.Window = true;
        }

        static void BusyBlocksInstall()
        {
            Func<string> gate = Updates.Gate;
            Func<bool> busy = Updates.Busy;
            Action<string, string, Action<long, long>, Func<bool>> downloader = Updates.Downloader;
            int downloads = 0;
            try
            {
                Updates.Gate = delegate { return null; };
                Updates.Downloader = delegate (string url, string path, Action<long, long> progress, Func<bool> cancelled) { downloads++; File.WriteAllText(path, "x"); };
                Updates.Busy = delegate { return true; };
                UpdateInfo r = new UpdateInfo();
                r.Newer = true;
                r.Latest = "99.2.0";
                r.MsiUrl = "https://github.com/Baldissera88/NotifyVice/releases/download/v99.2.0/NotifyVice.msi";
                r.ExeUrl = "https://github.com/Baldissera88/NotifyVice/releases/download/v99.2.0/NotifyVice.exe";
                r.SumsUrl = "https://github.com/Baldissera88/NotifyVice/releases/download/v99.2.0/SHA256SUMS.txt";
                string why = null;
                string hash;
                try { Updates.Prepare(r, null, null, out hash); } catch (InvalidOperationException ex) { why = ex.Message; }
                Check(why == "NotifyVice installs the update when the send has finished." && downloads == 0, "no install starts while a send runs, and nothing is downloaded");
                Check(Updates.IsBusy, "Busy is read from the window");
                Updates.Busy = delegate { throw new InvalidOperationException(); };
                Check(!Updates.IsBusy, "a Busy that fails counts as not busy");
            }
            finally
            {
                Updates.Gate = gate;
                Updates.Busy = busy;
                Updates.Downloader = downloader;
            }
        }

        static void UpdateStepsAndJob()
        {
            Check(UpdateSteps.Count == 5 && UpdateSteps.Number(UpdateStep.Downloading) == 1 && UpdateSteps.Number(UpdateStep.Starting) == 5 && UpdateSteps.Counter(UpdateStep.Installing) == "Step 4 of 5", "the update has five steps, counted from 1");
            string all = "";
            foreach (UpdateStep s in Enum.GetValues(typeof(UpdateStep))) all += UpdateSteps.Text(s, "2.3.0", true) + "|";
            Check(all.Contains("Downloading NotifyVice 2.3.0") && all.Contains("Checking the download") && all.Contains("Closing NotifyVice") && all.Contains("Installing NotifyVice 2.3.0. Windows asks for administrator rights.") && all.Contains("Starting NotifyVice again"), "each step says what NotifyVice is doing now");
            Check(UpdateSteps.Text(UpdateStep.Installing, "2.3.0", false) == "Replacing NotifyVice.exe\u2026", "a copy says it replaces the exe");

            string dir = Path.Combine(Path.GetTempPath(), "NotifyVice-update-" + "9.9.9");
            string file = Path.Combine(dir, "NotifyVice.msi");
            UpdateJob j = Job(true, file);
            Check(j.Msi && j.Hash == new string('a', 64) && j.Pid == 4242 && j.Reopen.Length == 1 && j.Reopen[0] == "--demo" && j.Version == "9.9.9", "the helper reads its arguments: kind, hash, file, program, process and what to start with");
            UpdateJob old = new UpdateJob(new string[] { "--apply-update", "exe", file, "C:\\x\\NotifyVice.exe", "1" });
            Check(!old.Msi && old.Hash == null && old.Reopen.Length == 0, "the arguments without a hash still read");

            RecordedUpdate ui = new RecordedUpdate();
            string ran = "";
            j.Close = delegate { ran += "close;"; return null; };
            j.Install = delegate { ran += "install;"; return null; };
            j.StartAgain = delegate { ran += "start;"; return null; };
            j.Run(ui);
            Check(ui.Steps() == "Closing,Installing,Starting,Finish" && ran == "close;install;start;" && j.Result == 0, "an update closes NotifyVice, installs and starts it again, one step after the other");

            j = Job(true, file);
            ui = new RecordedUpdate();
            ui.Choices.Enqueue(UpdateChoice.Retry);
            int tries = 0;
            j.Close = delegate { return null; };
            j.Install = delegate { return ++tries == 1 ? "Windows Installer stopped with code 1603." : null; };
            j.StartAgain = delegate { return null; };
            j.Run(ui);
            Check(ui.Steps() == "Closing,Installing,Failed,Installing,Starting,Finish" && tries == 2 && j.Result == 0 && ui.LastMessage.Contains("1603"), "Retry installs again, and NotifyVice starts when it worked");

            j = Job(true, file);
            ui = new RecordedUpdate();
            ui.Choices.Enqueue(UpdateChoice.ReleasePage);
            bool page = false;
            j.Close = delegate { return null; };
            j.Install = delegate { return "The installer could not start."; };
            j.StartAgain = delegate { return null; };
            j.OpenReleasePage = delegate { page = true; };
            j.Run(ui);
            Check(page && ui.Steps() == "Closing,Installing,Failed,Starting,Finish" && j.Result == 1, "the release page opens, and NotifyVice still starts again with the old version");

            j = Job(false, Path.Combine(dir, "NotifyVice.exe"));
            ui = new RecordedUpdate();
            j.Close = delegate { return null; };
            j.Install = delegate { throw new IOException("in use"); };
            j.StartAgain = delegate { return null; };
            j.Run(ui);
            Check(ui.Steps() == "Closing,Installing,Failed,Starting,Finish" && ui.LastMessage.Contains("in use") && j.Result == 1, "an install that throws is shown as a failure, not as a crash");

            Check(UpdateJob.ExitProblem(0, null) == null && UpdateJob.ExitProblem(3010, null) == null && UpdateJob.ExitProblem(1641, null) == null, "exit codes 0, 3010 and 1641 are a success");
            string p = UpdateJob.ExitProblem(1603, @"C:\x\install.log");
            Check(p.Contains("1603") && p.Contains(@"C:\x\install.log"), "a failure names its code and the log of Windows Installer");
            Check(UpdateJob.ExitProblem(1618, null).StartsWith("Another installation is running.", StringComparison.Ordinal), "another installation running is said in words");

            string args = Updates.HelperArgs(@"C:\Users\Alex\AppData\Local\NotifyVice\Updates\NotifyVice-update-2.3.0\NotifyVice.msi", new string('B', 64), @"C:\Program Files\NotifyVice\NotifyVice.exe", 77, new string[] { "--demo" });
            Check(args == "--apply-update msi:" + new string('b', 64) + " \"C:\\Users\\Alex\\AppData\\Local\\NotifyVice\\Updates\\NotifyVice-update-2.3.0\\NotifyVice.msi\" \"C:\\Program Files\\NotifyVice\\NotifyVice.exe\" 77 \"--demo\"", "the helper arguments keep their form: kind and hash, file, program, process, start options");
            Check(Updates.HelperArgs(@"C:\x\NotifyVice-update-1.0.0\NotifyVice.exe", null, @"D:\", 5, null) == "--apply-update exe \"C:\\x\\NotifyVice-update-1.0.0\\NotifyVice.exe\" \"D:\\\\\" 5", "a folder that ends in a backslash is quoted so that it reads back whole");
            string[] again = Updates.ReopenArgs(true);
            Check(again.Length == 1 && again[0] == "--demo" && Updates.ReopenArgs(false).Length == 0, "NotifyVice starts again with --demo only when it was started with --demo");
            UpdateJob round = new UpdateJob(SplitArgs(args));
            Check(round.Msi && round.Hash == new string('b', 64) && round.Pid == 77 && round.Reopen.Length == 1 && round.Reopen[0] == "--demo" && round.File.EndsWith("NotifyVice.msi") && round.Target.EndsWith("NotifyVice.exe"), "the helper arguments read back as they were written");
            Check(Updates.FolderVersion(file) == "9.9.9" && Updates.FolderVersion(@"C:\x\other\NotifyVice.msi") == null, "the version of an update is read from its folder");
        }

        static void UpdateCheckOfDownload()
        {
            Func<string> gate = Updates.Gate;
            Action<string, string, Action<long, long>, Func<bool>> downloader = Updates.Downloader;
            string work = null;
            try
            {
                byte[] pkg = Encoding.ASCII.GetBytes("pretend this is the new NotifyVice!");
                string good;
                using (System.Security.Cryptography.SHA256 sha = System.Security.Cryptography.SHA256.Create())
                {
                    StringBuilder sb = new StringBuilder();
                    foreach (byte b in sha.ComputeHash(pkg)) sb.Append(b.ToString("x2"));
                    good = sb.ToString();
                }
                string sums = good + "  NotifyVice.exe\n" + good + "  NotifyVice.msi\n";
                bool tamper = false;
                bool dropSums = false;
                Updates.Gate = delegate { return null; };
                Updates.Downloader = delegate (string url, string path, Action<long, long> progress, Func<bool> cancelled)
                {
                    byte[] data = url.EndsWith("SHA256SUMS.txt") ? Encoding.ASCII.GetBytes(dropSums ? "nothing\n" : sums) : (tamper ? Encoding.ASCII.GetBytes("changed") : pkg);
                    File.WriteAllBytes(path, data);
                    if (progress != null) { progress(data.Length / 2, data.Length); progress(data.Length, data.Length); }
                };
                UpdateInfo r = new UpdateInfo();
                r.Newer = true;
                r.Latest = "99.1.0";
                r.MsiUrl = "https://github.com/Baldissera88/NotifyVice/releases/download/v99.1.0/NotifyVice.msi";
                r.ExeUrl = "https://github.com/Baldissera88/NotifyVice/releases/download/v99.1.0/NotifyVice.exe";
                r.SumsUrl = "https://github.com/Baldissera88/NotifyVice/releases/download/v99.1.0/SHA256SUMS.txt";
                List<string> seen = new List<string>();
                string hash;
                string file = Updates.Prepare(r, delegate (UpdateStep s, int pct) { string t = s + (pct >= 0 ? ":" + pct : ""); if (seen.Count == 0 || seen[seen.Count - 1] != t) seen.Add(t); }, null, out hash);
                work = Path.GetDirectoryName(file);
                Check(File.Exists(file) && hash == good && Path.GetFileName(file) == (Updates.IsInstalled ? "NotifyVice.msi" : "NotifyVice.exe") && work.StartsWith(Updates.UpdatesRoot, StringComparison.OrdinalIgnoreCase), "a checked download is kept in the user's update folder and its hash is given");
                Check(string.Join(",", seen.ToArray()) == "Downloading:0,Downloading:48,Downloading:100,Checking", "the download reports its percent, then the check");

                using (FileStream held = Updates.OpenChecked(file, hash))
                {
                    bool locked = false;
                    try { File.WriteAllText(file, "x"); } catch (IOException) { locked = true; }
                    Check(locked, "the checked file cannot be changed while it is held for the installer");
                }
                File.WriteAllBytes(file, Encoding.ASCII.GetBytes("swapped"));
                bool swapped = false;
                try { Updates.OpenChecked(file, hash).Dispose(); } catch (InvalidOperationException ex) { swapped = ex.Message.Contains("changed after it was checked"); }
                Check(swapped, "a file that was swapped after the check is not installed");
                bool nohash = false;
                try { Updates.OpenChecked(file, null).Dispose(); } catch (InvalidOperationException) { nohash = true; }
                Check(nohash, "without a checksum nothing is installed");

                tamper = true;
                string why = null;
                try { Updates.Prepare(r, null, null, out hash); } catch (InvalidOperationException ex) { why = ex.Message; }
                Check(why != null && why.Contains("does not match its checksum"), "a download that does not match the checksums is refused");
                tamper = false;
                dropSums = true;
                why = null;
                try { Updates.Prepare(r, null, null, out hash); } catch (InvalidOperationException ex) { why = ex.Message; }
                Check(why != null && why.Contains("does not list"), "a checksum list without the file is refused");
                dropSums = false;
                Updates.Gate = delegate { return "No update check in Windows PE."; };
                why = null;
                try { Updates.Prepare(r, null, null, out hash); } catch (InvalidOperationException ex) { why = ex.Message; }
                Check(why == "No update check in Windows PE.", "nothing is downloaded when the device does not allow it");
            }
            finally
            {
                Updates.Gate = gate;
                Updates.Downloader = downloader;
                try { if (work != null) Directory.Delete(work, true); } catch (Exception) { }
            }
        }
    }
}
