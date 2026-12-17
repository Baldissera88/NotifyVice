namespace NotifyVice
{
    using System;
    using System.Threading;
    using System.Windows.Forms;
    using Vice.Shared;

    // The version card on Home and on the classic start page: NotifyVice's side of src/VersionCard.cs and src/Ui.VersionCard.cs.
    public sealed partial class MainForm
    {
        VersionCardDriver versionDriver;

        // One model for the window; each start page has its own card that shows it.
        VersionCardDriver VersionDriver
        {
            get
            {
                if (versionDriver != null) return versionDriver;
                versionDriver = new VersionCardDriver(new CardHost(this), this);
                if (Program.Start.Shot != null) VersionHost.Shot(versionDriver.Model, Program.Start.UpdateState, AppInfo.Version, DateTime.Now);
                FormClosed += delegate { versionDriver.Dispose(); };
                UpdatesUi.SettingChanged = delegate { versionDriver.Model.Refresh(); };
                return versionDriver;
            }
        }

        VersionCard NewVersionCard()
        {
            VersionCard c = new VersionCard(VersionDriver.Model);
            c.Font = Fonts.Ui;
            c.UiScale = Dpi.Scale;
            return c;
        }

        // The check at once when the window is shown, then every 6 hours. Not in a picture: it shows its made-up state.
        void OpenVersionCard()
        {
            if (Program.Start.Shot != null) return;
            VersionDriver.Open();
        }

        // True while a start page with the card is on screen.
        bool VersionCardVisible
        {
            get { return versionDriver != null && (WelcomeVisible || shellHomeShown); }
        }

        sealed class CardHost : IVersionHost
        {
            readonly MainForm f;
            bool? msi;

            public CardHost(MainForm f) { this.f = f; }

            public string Product { get { return "NotifyVice"; } }
            public string Version { get { return AppInfo.Version; } }
            public string BuildDate { get { return AppInfo.BuildDate; } }

            public bool IsMsi
            {
                get
                {
                    if (Program.Start.Shot != null) return true;
                    if (!msi.HasValue) msi = Updates.IsInstalled;
                    return msi.Value;
                }
            }

            public VersionCardColors Colors
            {
                get
                {
                    Theme t = f.theme ?? Theme.Light();
                    VersionCardColors c = new VersionCardColors();
                    c.Back = t.Bg.ToArgb();
                    c.Card = t.Card.ToArgb();
                    c.Line = t.Stroke.ToArgb();
                    c.Text = t.Text.ToArgb();
                    c.Text2 = t.Text2.ToArgb();
                    c.Accent = t.Accent.ToArgb();
                    c.OnAccent = t.OnAccent.ToArgb();
                    c.Hover = t.Hover.ToArgb();
                    c.Ok = t.OkFg.ToArgb();
                    c.Warn = t.WarnFg.ToArgb();
                    c.Err = t.ErrFg.ToArgb();
                    return c;
                }
            }

            // The gate with the policy taken out: the card says the policy by itself.
            public string Quiet { get { return UpdateGate.ForThisDevice(UpdatesUi.ShotRun, true); } }

            public bool PolicyOff { get { return Updates.BlockedByPolicy; } }

            // NotifyVice has one policy value for both: DisableUpdateCheck. A picture can show the card without Update.
            public bool InstallOff { get { return Program.Start.Shot != null && Program.Start.UpdateState == "noinstall"; } }

            public bool CheckOn { get { return Prefs.GetBool("UpdateCheck", true); } }

            public void CheckNow(Action<VersionCheck> done)
            {
                // While an install runs or waits, the answer that started it stays.
                if ((f.updInstalling || f.updWaiting != null) && UpdatesUi.Last != null) { done(VersionHost.ToCard(UpdatesUi.Last)); return; }
                Updates.CheckAsync(delegate (UpdateInfo r)
                {
                    f.UpdOnUi(delegate { f.UpdFound(r); });
                    done(VersionHost.ToCard(r));
                });
            }

            // Looks at the release again, then installs what it found, as Install in the status bar does.
            public void Install(VersionCheck shown, Action<VersionCheck> resolved)
            {
                UpdateInfo old = f.updPending ?? UpdatesUi.Last;
                Thread th = new Thread(delegate ()
                {
                    UpdateInfo fresh = null;
                    try { fresh = Updates.Check(); }
                    catch (Exception) { fresh = null; }
                    UpdateInfo go = VersionHost.PickForInstall(old, fresh);
                    bool ok = fresh != null && (fresh.Error == null || VersionHost.IsPublishing(fresh));
                    resolved(ok ? VersionHost.ToCard(fresh) : null);
                    f.UpdOnUi(delegate
                    {
                        if (fresh != null && fresh.Error == null) f.UpdFound(fresh);
                        if (VersionHost.IsPublishing(fresh))
                        {
                            MessageBox.Show(f, fresh.Error, "Update NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return;
                        }
                        if (go == null)
                        {
                            f.updPending = null;
                            if (f.updNote != null) f.updNote.Visible = false;
                            return;
                        }
                        f.UpdInstall(go);
                    });
                });
                th.IsBackground = true;
                th.Start();
            }

            public void WhatsNew()
            {
                UpdateInfo r = f.updPending ?? UpdatesUi.Last;
                if (r != null && r.Newer) { f.UpdDetails(r); return; }
                UpdatesUi.OpenUrl(Updates.ReleasesUrl);
            }
        }
    }
}
