namespace NotifyVice.Tests
{
    using System;
    using System.IO;
    using Vice.Shared;

    // NotifyVice's side of the version card: the answers of Updates in the card's words, what Update installs, the quiet
    // places, the pictures, and that Home and the classic start page show the card. The shared card is tested too.
    public static class VersionHostTests
    {
        public static void Run()
        {
            Vice.Shared.Tests.VersionCardTests.Run(T.Check);
            Answers();
            Pick();
            Quiet();
            Shots();
            Options();
            Wired();
        }

        static UpdateInfo Info(string latest, bool newer, string error)
        {
            UpdateInfo r = new UpdateInfo();
            r.Latest = latest;
            r.Newer = newer;
            r.Error = error;
            r.CheckedUtc = new DateTime(2026, 12, 16, 7, 41, 0, DateTimeKind.Utc);
            return r;
        }

        static UpdateInfo Publishing()
        {
            UpdateInfo r = Info("3.1.0", true, null);
            r.Url = Updates.ReleasesUrl + "/tag/v3.1.0";
            Updates.StillPublishing(r);
            return r;
        }

        static void Answers()
        {
            T.Check(VersionHost.ToCard(null) == null, "card: no answer gives none");
            VersionCheck c = VersionHost.ToCard(Info("3.1.0", true, null));
            T.Check(c.Latest == "3.1.0" && c.Newer && c.Error == null && c.CheckedUtc.Hour == 7, "card: a newer release");
            c = VersionHost.ToCard(Info(null, true, "GitHub could not be reached."));
            T.Check(!c.Newer && c.Error == "GitHub could not be reached.", "card: an error is never news");
            UpdateInfo p = Publishing();
            T.Check(VersionHost.IsPublishing(p) && !p.Newer, "card: a release still being published is found");
            T.Check(!VersionHost.IsPublishing(Info("3.1.0", true, null)) && !VersionHost.IsPublishing(Info(null, false, "GitHub could not be reached.")), "card: other answers are not publishing");
            c = VersionHost.ToCard(p);
            T.Check(c.Newer && c.Error == null && c.Latest == "3.1.0", "card: a release being published is ready, Update looks again");
        }

        static void Pick()
        {
            UpdateInfo shown = Info("3.1.0", true, null);
            UpdateInfo later = Info("3.1.1", true, null);
            T.Check(VersionHost.PickForInstall(shown, later) == later, "Update: the release looked at again is installed");
            T.Check(VersionHost.PickForInstall(shown, null) == shown, "Update: a look that failed keeps the card's release");
            T.Check(VersionHost.PickForInstall(shown, Info(null, false, "GitHub could not be reached.")) == shown, "Update: a look with an error keeps it too");
            T.Check(VersionHost.PickForInstall(shown, Info(AppInfo.Version, false, null)) == null, "Update: nothing when GitHub now says this is the latest");
            T.Check(VersionHost.PickForInstall(shown, Publishing()) == null, "Update: nothing while the files are still being added");
            // The files were attached after the release was published: the second look installs it.
            UpdateInfo done = Info("3.1.0", true, null);
            done.SumsUrl = Updates.ReleasesUrl + "/download/v3.1.0/" + Updates.SumsName;
            done.MsiUrl = Updates.ReleasesUrl + "/download/v3.1.0/" + Updates.MsiName;
            T.Check(VersionHost.PickForInstall(Publishing(), done) == done, "Update: a release whose files came later installs");
        }

        static void Quiet()
        {
            UpdateContext c = new UpdateContext();
            c.Window = true;
            c.Policy = true;
            T.Check(VersionHost.Quiet(c) == null && c.Policy, "card: the policy is not a quiet place, the card says it by itself");
            c.WinPE = true;
            T.Check(VersionHost.Quiet(c) == "No update check in Windows PE.", "card: Windows PE is quiet");
            c = new UpdateContext();
            T.Check(VersionHost.Quiet(c) == UpdateGate.NoWindow, "card: no window, no check");
            T.Check(VersionHost.Quiet(null) == UpdateGate.NoWindow, "card: no context, no check");
            foreach (string what in new string[] { "System", "TaskSequence", "Oobe", "Screenshot" })
            {
                UpdateContext q = new UpdateContext();
                q.Window = true;
                typeof(UpdateContext).GetField(what).SetValue(q, true);
                T.Check(VersionHost.Quiet(q) != null, "card: quiet when " + what);
            }
            T.Check(Updates.FirstCheckAfter == TimeSpan.Zero && Updates.CheckEvery == TimeSpan.FromHours(6), "first check at once when the window is shown, then every 6 hours");
        }

        sealed class Host : IVersionHost
        {
            public string Product { get { return "NotifyVice"; } }
            public string Version { get { return "3.0.3"; } }
            public string BuildDate { get { return "16 December 2026"; } }
            public bool IsMsi { get { return true; } }
            public VersionCardColors Colors { get { return new VersionCardColors(); } }
            public string Quiet { get { return null; } }
            public bool PolicyOff { get { return false; } }
            public bool InstallOff { get { return false; } }
            public bool CheckOn { get { return true; } }
            public void CheckNow(Action<VersionCheck> done) { }
            public void Install(VersionCheck shown, Action<VersionCheck> resolved) { }
            public void WhatsNew() { }
        }

        static void Shots()
        {
            DateTime day = new DateTime(2026, 12, 16, 12, 0, 0, DateTimeKind.Local);
            string[] want = { "Checking for updates\u2026", "Up to date, checked at 08:41", "3.1.0 is ready", "GitHub could not be reached", "Update check is off", "Updates are managed by your organization", "3.1.0 is ready" };
            for (int k = 0; k < VersionHost.ShotStates.Length; k++)
            {
                VersionCardModel m = new VersionCardModel(new Host());
                VersionHost.Shot(m, VersionHost.ShotStates[k], "3.0.3", day);
                T.Equal(want[k], m.View().Status, "picture of the card: " + VersionHost.ShotStates[k]);
            }
            VersionCardModel d = new VersionCardModel(new Host());
            VersionHost.Shot(d, null, "3.0.3", day);
            T.Check(d.State == VersionCardState.UpToDate, "picture of the card: up to date when no state is given");
            T.Check(VersionHost.NextMinor("3.0.3") == "3.1.0" && VersionHost.NextMinor("x") == "3.1.0" && VersionHost.NextMinor("4.9.1") == "4.10.0", "picture of the card: the next version");
        }

        static void Options()
        {
            T.Equal("available", StartOptions.Parse(new string[] { "--demo", "--update", "Available" }).UpdateState, "--update takes a state");
            T.Equal("failed", StartOptions.Parse(new string[] { "--update=failed" }).UpdateState, "--update=state");
            StartOptions o = StartOptions.Parse(new string[] { "--update", "soon" });
            T.Check(o.UpdateState == null && o.Ignored.Contains("--update"), "--update with an unknown state is ignored");
            T.Check(StartOptions.IsGui(new string[] { "--demo", "--update", "off" }), "--update opens the window");
        }

        static string Src(string name)
        {
            return File.ReadAllText(Path.Combine("src", name));
        }

        static void Wired()
        {
            T.Check(Src("Ui.ShellHost.cs").Contains("shellHome.VersionCard = NewVersionCard();"), "card on Home");
            T.Check(Src("Ui.Welcome.cs").Contains("startPage.VersionCard = NewVersionCard();"), "card on the classic start page");
            string up = Src("Ui.Update.cs");
            T.Check(up.Contains("OpenVersionCard();") && !up.Contains("FirstCheckAfter.TotalMilliseconds") && !up.Contains("updTimer"), "the check at open is the card's, with no delay");
            T.Check(Src("Ui.VersionHost.cs").Contains("if (Program.Start.Shot != null) return;"), "no check in a picture");
            T.Check(up.Contains("versionDriver.Model.CheckNow()"), "Check now shows on the card when it is in view");
        }
    }
}
