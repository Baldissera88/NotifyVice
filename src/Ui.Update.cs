namespace NotifyVice
{
    using System;
    using System.Drawing;
    using System.Globalization;
    using System.Runtime.InteropServices;
    using System.Threading;
    using System.Windows.Forms;

    // What the window does with the answer from GitHub, and the start of the update helper.
    public static class UpdatesUi
    {
        // The last answer from GitHub in this run.
        public static UpdateInfo Last;
        // Set by the main window: asks and installs.
        public static Action<UpdateInfo> Install;
        // Screenshots show this instead of asking GitHub.
        public static UpdateInfo Demo;
        // Set for a --shot run: no check, no install. A run that cannot write settings counts as one.
        public static bool Screenshot;
        // Set by the main window: a change of the setting Check for updates, for the version card.
        public static Action SettingChanged;

        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        public static bool ShotRun
        {
            get { return Screenshot || Prefs.ReadOnly; }
        }

        // The version in use: the real one, or the made-up older one of a screenshot.
        public static string Have
        {
            get { return Demo != null ? "3.0.0" : AppInfo.Version; }
        }

        public static UpdateInfo DemoInfo()
        {
            UpdateInfo r = new UpdateInfo();
            r.Latest = "3.0.1";
            r.Newer = true;
            r.Url = Updates.ReleasesUrl + "/tag/v3.0.1";
            r.MsiUrl = Updates.ReleasesUrl + "/download/v3.0.1/" + Updates.MsiName;
            r.ExeUrl = Updates.ReleasesUrl + "/download/v3.0.1/" + Updates.ExeName;
            r.SumsUrl = Updates.ReleasesUrl + "/download/v3.0.1/" + Updates.SumsName;
            r.CheckedUtc = DateTime.UtcNow.AddMinutes(-3);
            r.Notes = ReleaseNotes.Section(ReleaseNotes.Changelog, "3.0.0");
            if (string.IsNullOrEmpty(r.Notes)) r.Notes = "No release notes were published with this version.";
            return r;
        }

        // Why no check may happen now, or null. Runs on any thread.
        public static string CheckBlocked()
        {
            return UpdateGate.ForThisDevice(ShotRun, false);
        }

        // Why no install may start now, or null: the same places as the check, in the words of an install.
        public static string InstallBlocked()
        {
            return UpdateGate.ForThisDevice(ShotRun, false, true);
        }

        public static void OpenUrl(string url)
        {
            MainForm.OpenUrl(url);
        }

        static string WhenText(DateTime utc)
        {
            return utc.ToLocalTime().ToString("d MMMM yyyy HH:mm", CultureInfo.CurrentCulture);
        }

        // The line for Settings > Updates (AppHooks.UpdateStatus): the version in use, the answer of the last check and when it was made.
        public static string StatusText()
        {
            UpdateInfo r = Demo ?? Last;
            string blocked = Demo != null ? null : Updates.Blocked;
            DateTime? last = Demo != null ? (DateTime?)Demo.CheckedUtc : Updates.LastChecked;
            string when = last.HasValue ? " Last checked " + WhenText(last.Value) + "." : " Not checked yet.";
            string where = " Releases are published on " + Updates.ReleasesUrl + ".";
            if (blocked != null) return blocked + where;
            if (r == null) return "You have NotifyVice " + AppInfo.Version + "." + when + where;
            if (r.Error != null) return r.Error + when + where;
            if (r.Newer) return "NotifyVice " + r.Latest + " is out. You have " + Have + "." + when + where;
            return "You have the latest version, " + AppInfo.Version + "." + when;
        }

        // The helper started with --apply-update, from a copy of NotifyVice.exe in the work folder. Returns the exit code.
        public static int Apply(string[] args)
        {
            if (args == null || args.Length < 5) return 2;
            UpdateJob job = new UpdateJob(args);
            try { Application.EnableVisualStyles(); } catch (InvalidOperationException) { }
            try { SetProcessDPIAware(); } catch (Exception) { }
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) Dpi.Scale = Math.Max(1f, g.DpiX / 96f);
            }
            catch (Exception) { }
            Fonts.Init();
            using (UpdaterForm f = new UpdaterForm(job.Version, Theme.Named(Theme.SavedName()), false))
            {
                f.Shown += delegate { ThreadPool.QueueUserWorkItem(delegate { job.Run(f); }); };
                Application.Run(f);
            }
            return job.Result;
        }
    }

    // In the status bar: a newer NotifyVice is out. Installs only when Install is clicked.
    public sealed class UpdateNote : FlatControl
    {
        public event EventHandler InstallClicked;
        public event EventHandler DetailsClicked;
        bool working;
        int hot;
        Rectangle rInstall, rDetails;

        public UpdateNote()
        {
            TabStop = true;
            Cursor = Cursors.Default;
        }

        // action false: the note only says what is happening, with nothing to click.
        public void Say(string text, bool action)
        {
            Text = text;
            working = !action;
            AccessibleName = text;
            Cursor = Cursors.Default;
            Fit();
            Invalidate();
        }

        static int W(string s, Font f)
        {
            return Draw.Measure(s, f).Width;
        }

        void Fit()
        {
            int w = Dpi.S(12) + W(Text, Fonts.Ui);
            if (!working) w += Dpi.S(8) + W("·", Fonts.Ui) + Dpi.S(8) + W("Install", Fonts.UiSemibold) + Dpi.S(8) + W("·", Fonts.Ui) + Dpi.S(8) + W("Details", Fonts.UiSemibold);
            Width = w + Dpi.S(8);
        }

        void Place()
        {
            int x = Dpi.S(6) + W(Text, Fonts.Ui) + Dpi.S(8);
            if (working) { rInstall = rDetails = Rectangle.Empty; return; }
            x += W("·", Fonts.Ui) + Dpi.S(8);
            rInstall = new Rectangle(x, 0, W("Install", Fonts.UiSemibold), Height);
            x += rInstall.Width + Dpi.S(8) + W("·", Fonts.Ui) + Dpi.S(8);
            rDetails = new Rectangle(x, 0, W("Details", Fonts.UiSemibold), Height);
        }

        int At(Point p)
        {
            Place();
            if (rInstall.Contains(p)) return 1;
            if (rDetails.Contains(p)) return 2;
            return 0;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int h = working ? 0 : At(e.Location);
            if (h == hot) return;
            hot = h;
            Cursor = h != 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hot = 0;
            Cursor = Cursors.Default;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (working || e.Button != MouseButtons.Left) return;
            int h = At(e.Location);
            if (h == 1 && InstallClicked != null) InstallClicked(this, EventArgs.Empty);
            else if (h == 2 && DetailsClicked != null) DetailsClicked(this, EventArgs.Empty);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (!working && (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) && InstallClicked != null)
            {
                InstallClicked(this, EventArgs.Empty);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        void DrawAction(Graphics g, string text, Rectangle r, bool on)
        {
            Font f = on ? new Font(Fonts.UiSemibold, FontStyle.Underline) : Fonts.UiSemibold;
            try { Draw.Text(g, text, f, r, T.Accent, Draw.Line); }
            finally { if (on) f.Dispose(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : T.Bg);
            Place();
            int x = Dpi.S(6);
            int tw = W(Text, Fonts.Ui);
            Draw.Text(g, Text, Fonts.Ui, new Rectangle(x, 0, tw + 2, Height), T.Text2, Draw.Line);
            if (working) return;
            int dot = W("·", Fonts.Ui);
            Draw.Text(g, "·", Fonts.Ui, new Rectangle(x + tw + Dpi.S(8), 0, dot + 2, Height), T.Text3, Draw.Line);
            DrawAction(g, "Install", rInstall, hot == 1);
            Draw.Text(g, "·", Fonts.Ui, new Rectangle(rInstall.Right + Dpi.S(8), 0, dot + 2, Height), T.Text3, Draw.Line);
            DrawAction(g, "Details", rDetails, hot == 2);
            if (Focused && ShowFocusCues) using (Pen p = new Pen(T.Accent)) g.DrawRectangle(p, 1, 1, Width - 3, Height - 3);
        }
    }

    // Asks before an update is downloaded: the version you have and the new one, what Install does, the notes, and the buttons.
    public sealed class UpdateDialog : PageForm
    {
        public UpdateDialog(Theme t, UpdateInfo r, bool msi) : base("Update NotifyVice", t)
        {
            Size = new Size(Dpi.S(720), Dpi.S(640));
            Add(new SectionTitle("NotifyVice " + r.Latest + " is out"));
            SettingRow row = new SettingRow(Glyphs.Info, "You have " + UpdatesUi.Have, InstallLine(msi), null);
            row.Value = "New: " + r.Latest;
            Add(row);
            string date;
            string notes = ReleaseNotes.Tidy(r.Notes, out date);
            Add(new SectionTitle("What's new in " + r.Latest));
            Add(new NotesCard(notes, date));
            bClose.Text = "Not now";
            bClose.Primary = false;
            bClose.AutoWidth();
            bClose.Width = Math.Max(bClose.Width + Dpi.S(8), Dpi.S(96));
            bClose.ApplyTheme(t);
            // Docked from the right: Not now, then Release page, then Install.
            NotesDraw.Footer(this, footer, theme, "Release page", DialogResult.No, false);
            NotesDraw.Footer(this, footer, theme, "Install", DialogResult.Yes, true);
            NotesDraw.ThemeScroll(this, delegate { return theme; });
        }

        // What Install does, in one short line.
        public static string InstallLine(bool msi)
        {
            return msi
                ? "Install downloads NotifyVice.msi, checks it against the release's checksums and installs it. NotifyVice closes and opens again. Windows asks for administrator rights."
                : "Install downloads NotifyVice.exe, checks it against the release's checksums and replaces this copy. NotifyVice closes and opens again.";
        }
    }

    public sealed partial class MainForm
    {
        UpdateNote updNote;
        UpdateInfo updPending, updWaiting;
        bool updInstalling;
        // Set by the worker before it closes the update window when the helper took over, so it is never read too early.
        volatile bool updHandedOff;
        System.Windows.Forms.Timer updIdle;

        void UpdOnUi(MethodInvoker a)
        {
            try
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke(a);
            }
            catch (InvalidOperationException) { }
        }

        // Right after the window is shown, then every 6 hours while NotifyVice is open.
        partial void InitUpdates()
        {
            Updates.Gate = UpdatesUi.CheckBlocked;
            Updates.Busy = delegate { return busy; };
            UpdatesUi.Install = delegate (UpdateInfo r) { UpdOnUi(delegate { UpdInstall(r); }); };
            if (UpdatesUi.ShotRun) return;
            ThreadPool.QueueUserWorkItem(delegate { Updates.CleanUp(); });
            // An install was started before this start: say so when it did not change the version.
            string expected = Prefs.Get(Updates.ExpectedPref, null);
            if (!string.IsNullOrEmpty(expected))
            {
                Prefs.Remove(Updates.ExpectedPref);
                string still = Updates.NotInstalled(expected, AppInfo.Version);
                if (still == null) Count("update_installed");
                else
                {
                    System.Windows.Forms.Timer once = new System.Windows.Forms.Timer();
                    once.Interval = 1500;
                    once.Tick += Safe.Wrap(delegate
                    {
                        once.Stop();
                        once.Dispose();
                        if (IsDisposed) return;
                        if (MessageBox.Show(this, still + "\r\n\r\nOpen the release page?", "Update NotifyVice", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                            UpdatesUi.OpenUrl(Updates.ReleasesUrl);
                    });
                    once.Start();
                }
            }
            // At once when the window is shown, then every 6 hours, one check at a time: the version card runs them and shows the answer.
            Shown += Safe.Wrap(delegate { OpenVersionCard(); });
            FormClosed += delegate
            {
                if (updIdle != null) updIdle.Stop();
            };
        }

        // Check now, from Settings or the Help menu: asks GitHub and says what it found.
        partial void CheckForUpdatesNow()
        {
            // With the card in view, the answer shows on the card.
            if (VersionCardVisible && Updates.Blocked == null) { versionDriver.Model.CheckNow(); return; }
            string blocked = Updates.Blocked;
            if (blocked != null)
            {
                MessageBox.Show(this, blocked, "Update NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Status("Checking GitHub…");
            Updates.CheckAsync(delegate (UpdateInfo r) { UpdOnUi(delegate { UpdChecked(r); }); });
        }

        void UpdChecked(UpdateInfo r)
        {
            Status("");
            if (r == null) return;
            if (r.Error != null)
            {
                MessageBox.Show(this, r.Error, "Update NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            UpdatesUi.Last = r;
            if (versionDriver != null) versionDriver.Model.Learned(VersionHost.ToCard(r));
            if (!r.Newer)
            {
                MessageBox.Show(this, "You have the latest version, NotifyVice " + AppInfo.Version + ".", "Update NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            updPending = r;
            UpdShowNote(r);
            UpdInstall(r);
        }

        // What's new: every version in the changelog that is inside the exe.
        partial void ShowWhatsNew()
        {
            string log = ReleaseNotes.Changelog;
            if (string.IsNullOrEmpty(log))
                log = "This copy of NotifyVice has no changelog inside it. Every version and what changed in it is on the [release page](" + Updates.ReleasesUrl + ").";
            DialogResult a;
            using (NotesForm f = new NotesForm(theme, "What's new in NotifyVice", "What's new", "Every version of NotifyVice and what changed in it, newest first.", log))
            {
                f.AddButton("Release page", DialogResult.No, false);
                a = f.ShowDialog(this);
            }
            if (a == DialogResult.No) UpdatesUi.OpenUrl(Updates.ReleasesUrl);
            Count("whatsnew");
        }

        void UpdFound(UpdateInfo r)
        {
            if (r == null || r.Error != null) return;
            UpdatesUi.Last = r;
            if (!r.Newer) return;
            updPending = r;
            UpdShowNote(r);
        }

        void UpdShowNote(UpdateInfo r)
        {
            if (updNote == null)
            {
                updNote = new UpdateNote();
                updNote.Dock = DockStyle.Right;
                updNote.InstallClicked += Safe.Wrap(delegate
                {
                    if (updPending == null) return;
                    if (updPending.CanInstall) UpdInstall(updPending);
                    else UpdDetails(updPending);
                });
                updNote.DetailsClicked += Safe.Wrap(delegate { if (updPending != null) UpdDetails(updPending); });
                statusBar.Controls.Add(updNote);
                // Left of the version at the right end of the bar.
                statusBar.Controls.SetChildIndex(updNote, 1);
                themed.Add(updNote);
                updNote.ApplyTheme(theme);
            }
            updNote.Say("NotifyVice " + r.Latest + " is out", true);
            updNote.Visible = true;
        }

        // The notes of the new version, with Release page and, when a file can be installed, Install. The browser opens only from Release page.
        void UpdDetails(UpdateInfo r)
        {
            string date;
            string notes = ReleaseNotes.Tidy(r.Notes, out date);
            if (notes.Length == 0) notes = "No release notes were published with this version.";
            DialogResult a;
            using (NotesForm f = new NotesForm(theme, "NotifyVice " + r.Latest, "NotifyVice " + r.Latest + " is out", date == null ? "You have " + UpdatesUi.Have + "." : "Released " + date + ". You have " + UpdatesUi.Have + ".", notes))
            {
                f.AddButton("Release page", DialogResult.No, false);
                if (r.CanInstallWith(Updates.IsInstalled)) f.AddButton("Install", DialogResult.Yes, true);
                a = f.ShowDialog(this);
            }
            if (a == DialogResult.No) UpdatesUi.OpenUrl(r.Url);
            else if (a == DialogResult.Yes) UpdInstall(r);
        }

        void UpdInstall(UpdateInfo r)
        {
            if (r == null || updInstalling || updWaiting != null) return;
            bool msi = Updates.IsInstalled;
            if (!r.CanInstallWith(msi)) { UpdDetails(r); return; }
            string why = UpdatesUi.InstallBlocked();
            if (why != null) { UpdWaits(r, why); return; }
            DialogResult a;
            using (UpdateDialog d = new UpdateDialog(theme, r, msi)) a = d.ShowDialog(this);
            if (a == DialogResult.No) { UpdatesUi.OpenUrl(r.Url); return; }
            if (a != DialogResult.Yes) return;
            why = UpdatesUi.InstallBlocked();
            if (why != null) { UpdWaits(r, why); return; }
            if (Updates.IsBusy) { UpdWaitForIdle(r); return; }
            UpdRun(r, msi);
        }

        // A send, resend, withdraw or delete is running: the install starts when it has finished.
        void UpdWaitForIdle(UpdateInfo r)
        {
            updWaiting = r;
            Status(Updates.BusyText);
            if (updNote != null) updNote.Say("NotifyVice " + r.Latest + " installs when the send has finished", false);
            if (updIdle == null)
            {
                updIdle = new System.Windows.Forms.Timer();
                updIdle.Interval = 1000;
                updIdle.Tick += Safe.Wrap(delegate
                {
                    if (updWaiting == null || Updates.IsBusy) return;
                    updIdle.Stop();
                    UpdateInfo go = updWaiting;
                    updWaiting = null;
                    string why = UpdatesUi.InstallBlocked();
                    if (why != null) { UpdWaits(go, why); if (updNote != null) updNote.Say("NotifyVice " + go.Latest + " is out", true); return; }
                    UpdRun(go, Updates.IsInstalled);
                });
            }
            updIdle.Start();
        }

        // The question when an update cannot start now.
        void UpdWaits(UpdateInfo r, string why)
        {
            string text = "NotifyVice " + r.Latest + " is out. " + why + "\r\n\r\nOpen the release page?";
            if (MessageBox.Show(this, text, "Update NotifyVice", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes) UpdatesUi.OpenUrl(r.Url);
        }

        void UpdRun(UpdateInfo r, bool msi)
        {
            updInstalling = true;
            string[] reopen = Updates.ReopenArgs(startedDemo);
            updHandedOff = false;
            // The update window of NotifyVice itself shows the download and the check. The helper that closes NotifyVice, installs
            // and starts it again shows the same window, so that it looks like one.
            using (UpdaterForm f = new UpdaterForm(r.Latest, theme, true))
            {
                f.Shown += delegate
                {
                    ThreadPool.QueueUserWorkItem(delegate { UpdWork(r, msi, reopen, f); });
                };
                f.ShowDialog(this);
            }
            updInstalling = false;
            if (updHandedOff)
            {
                Updates.HandedOff = true;
                Hide();
                Close();
                return;
            }
            if (updNote != null) updNote.Say("NotifyVice " + r.Latest + " is out", true);
            Status("");
        }

        // On a worker thread: downloads and checks, with Retry and the release page when it fails, then starts the helper and waits
        // until the helper's window is up. Sets updHandedOff when the helper took over, before the window is closed.
        void UpdWork(UpdateInfo r, bool msi, string[] reopen, UpdaterForm f)
        {
            while (true)
            {
                string file = null, hash = null, err = null;
                System.Diagnostics.Process helper = null;
                try
                {
                    file = Updates.Prepare(r, delegate (UpdateStep step, int pct)
                    {
                        string text = UpdateSteps.Text(step, r.Latest, msi);
                        if (pct > 0 && pct < 100) text = text.TrimEnd('…') + "… " + pct + " %";
                        f.Step(step, text);
                        UpdOnUi(delegate { if (updNote != null) updNote.Say(step == UpdateStep.Downloading ? "Downloading NotifyVice " + r.Latest + "…" + (pct > 0 ? " " + pct + " %" : "") : "Checking NotifyVice " + r.Latest + "…", false); });
                    }, delegate { return f.Cancelled; }, out hash);
                    // Closed during the check: nothing is installed. After this the window cannot be closed until the helper is up.
                    if (!f.Lock()) throw new OperationCanceledException();
                    f.Step(UpdateStep.Closing, UpdateSteps.Text(UpdateStep.Closing, r.Latest, msi));
                    UpdOnUi(delegate { if (updNote != null) updNote.Say("Installing NotifyVice " + r.Latest + "…", false); });
                    Prefs.Set(Updates.ExpectedPref, r.Latest);
                    helper = Updates.Launch(file, hash, reopen);
                }
                catch (OperationCanceledException) { f.Finish(); return; }
                catch (Exception ex) { err = ex.Message; }
                if (err == null)
                {
                    // The helper shows its window at the place of this one. This one goes when that one is up.
                    for (int i = 0; i < 50 && helper != null; i++)
                    {
                        try { helper.Refresh(); if (helper.MainWindowHandle != IntPtr.Zero || helper.HasExited) break; }
                        catch (Exception) { break; }
                        Thread.Sleep(100);
                    }
                    if (helper != null) helper.Dispose();
                    updHandedOff = true;
                    f.Finish();
                    return;
                }
                Prefs.Remove(Updates.ExpectedPref);
                f.Unlock();
                UpdateChoice c = f.Failed("NotifyVice " + r.Latest + " could not be installed automatically.\r\n\r\n" + err, null);
                if (c == UpdateChoice.Retry) continue;
                if (c == UpdateChoice.ReleasePage) UpdOnUi(delegate { UpdatesUi.OpenUrl(r.Url); });
                f.Finish();
                return;
            }
        }
    }
}
