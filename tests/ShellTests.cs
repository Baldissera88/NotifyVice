namespace NotifyVice.Tests
{
    using System;
    using System.Collections.Generic;
    using Keys = System.Windows.Forms.Keys;

    // The new layout: the rules behind it, and the model of Home.
    public static class ShellTests
    {
        public static void Run()
        {
            Layout();
            Policy();
            Fold();
            Keys_();
            Places();
            State();
            Crumbs();
            Fit();
            Home();
        }

        static void Layout()
        {
            T.Equal("classic", LayoutChoice.Resolve(null, null, null, false), "layout: nothing set is classic");
            T.Equal("new", LayoutChoice.Resolve(null, "new", null, false), "layout: the saved choice is used");
            T.Equal("new", LayoutChoice.Resolve(null, " NEW ", null, false), "layout: in any case, trimmed");
            T.Equal("classic", LayoutChoice.Resolve(null, "junk", null, false), "layout: an unknown saved choice is classic");
            T.Equal("new", LayoutChoice.Resolve(null, "classic", "new", false), "layout: --layout wins over the saved choice");
            T.Equal("classic", LayoutChoice.Resolve("classic", "new", "new", false), "layout: a policy wins over --layout (classic)");
            T.Equal("new", LayoutChoice.Resolve("new", "classic", "classic", false), "layout: a policy wins over --layout (new)");
            T.Equal("new", LayoutChoice.Resolve("classic", "classic", "new", true), "layout: --layout wins over a policy in a screenshot");
            T.Equal("classic", LayoutChoice.Resolve("classic", "new", null, true), "layout: a screenshot without --layout follows the policy");
            T.Equal("classic", LayoutChoice.Resolve(null, null, "junk", false), "layout: an unknown --layout is ignored");

            T.Equal("new", LayoutChoice.Picked("classic", "new"), "layout: picked switches to the saved one");
            T.Check(LayoutChoice.Picked("new", "new") == null, "layout: picked is null when the window shows it");
            T.Equal("classic", LayoutChoice.Picked("new", null), "layout: no saved choice is classic");
            T.Check(LayoutChoice.Picked("classic", "") == null, "layout: an empty saved choice keeps classic");

            T.Check(LayoutChoice.CanSwitch(null) && LayoutChoice.CanSwitch("junk"), "layout: no policy lets the user switch");
            T.Check(!LayoutChoice.CanSwitch("new") && !LayoutChoice.CanSwitch("classic") && !LayoutChoice.CanSwitch(" New "), "layout: a policy hides every switch");
            T.Equal("new", LayoutChoice.Normalized("New"), "layout: Normalized");
            T.Check(LayoutChoice.Normalized("x") == null && LayoutChoice.Normalized(null) == null, "layout: Normalized of junk is null");
        }

        static void Policy()
        {
            MemoryRegistry reg = new MemoryRegistry();
            T.Check(LayoutChoice.FromPolicy(reg) == null && LayoutChoice.FromPolicy(null) == null, "layout policy: not set is no choice");
            string[] values = { "", "x", "  ", "Classic", "new", "NEW", " New " };
            string[] want = { null, null, null, "classic", "new", "new", "new" };
            bool all = true;
            for (int i = 0; i < values.Length; i++)
            {
                reg.Set(NotifyPolicy.Key, NotifyPolicy.Layout, values[i]);
                if (LayoutChoice.FromPolicy(reg) != want[i]) all = false;
            }
            T.Check(all, "layout policy: read ignoring case and spaces, anything else is not set");
        }

        static void Fold()
        {
            T.Check(ShellFold.ShouldFold(999, false, 1.0) && !ShellFold.ShouldFold(1000, false, 1.0), "fold: below 1000 pixels");
            T.Check(ShellFold.ShouldFold(1499, false, 1.5) && !ShellFold.ShouldFold(1500, false, 1.5), "fold: the limit follows the scale");
            T.Check(ShellFold.ShouldFold(1600, true, 1.0) && !ShellFold.ShouldFold(1600, false, 1.0), "fold: a wide window follows the saved choice");
            T.Check(!ShellFold.ShouldFold(900, false, 1.0, true) && ShellFold.ShouldFold(900, false, 1.0, false), "fold: Ctrl+B opens the sidebar of a narrow window");
            T.Check(ShellFold.ShouldFold(900, true, 1.0, false) && !ShellFold.ShouldFold(1400, false, 1.0, true), "fold: opening in a narrow window does not change a wide one");
            T.Check(ShellFold.ShouldFold(500, false, 0, false), "fold: a scale of 0 counts as 1");
            T.Check(ShellFold.IsNarrow(999, 1.0) && !ShellFold.IsNarrow(1000, 1.0), "fold: IsNarrow");
        }

        static void Keys_()
        {
            int alt = (int)Keys.Alt;
            string[] order = { "home", "compose", "devices", "sent", "activity" };
            bool all = true;
            for (int i = 0; i < 5; i++) if (ShellKeys.PlaceOf(alt | ((int)Keys.D1 + i)) != order[i]) all = false;
            T.Check(all, "keys: Alt+1 to Alt+5 are Home, Compose, Devices, Sent and Activity");
            T.Equal("home", ShellKeys.PlaceOf(alt | (int)Keys.Home), "keys: Alt+Home is Home");
            T.Check(ShellKeys.PlaceOf((int)(Keys.Control | Keys.D1)) == null && ShellKeys.PlaceOf((int)Keys.D1) == null, "keys: Ctrl+1 and 1 are not places");
            T.Check(ShellKeys.PlaceOf((int)(Keys.Control | Keys.Alt | Keys.D2)) == null, "keys: AltGr+2 is not a place");
            T.Check(ShellKeys.PlaceOf(alt | (int)Keys.D6) == null && ShellKeys.PlaceOf(alt | (int)Keys.D0) == null, "keys: only five digits are places");
            T.Check(ShellKeys.PlaceOf(alt | (int)Keys.Left) == null && ShellKeys.PlaceOf(alt | (int)Keys.Right) == null, "keys: Alt+Left and Alt+Right are Back and Forward");
            T.Check(ShellKeys.IsPalette((int)(Keys.Control | Keys.K)) && ShellKeys.IsPalette((int)(Keys.Control | Keys.P)), "keys: Ctrl+K and Ctrl+P open the palette");
            T.Check(!ShellKeys.IsPalette((int)Keys.K) && !ShellKeys.IsPalette((int)(Keys.Control | Keys.Shift | Keys.K)) && !ShellKeys.IsPalette((int)(Keys.Control | Keys.F)), "keys: other keys do not");
            T.Check(ShellKeys.IsFold((int)(Keys.Control | Keys.B)) && !ShellKeys.IsFold((int)Keys.B) && !ShellKeys.IsFold((int)(Keys.Control | Keys.Shift | Keys.B)), "keys: Ctrl+B folds");
            T.Equal("Alt+1", ShellKeys.Hint("home"), "keys: hint of Home");
            T.Equal("Alt+5", ShellKeys.Hint("activity"), "keys: hint of Activity");
            T.Equal("", ShellKeys.Hint("settings"), "keys: Settings has no Alt key");
        }

        static void Places()
        {
            T.Equal(6, ShellPlaces.All.Length, "places: six places");
            T.Equal(5, ShellPlaces.Main.Length, "places: five main places");
            T.Check(ShellPlaces.Is("sent") && ShellPlaces.Is("settings") && !ShellPlaces.Is("logs") && !ShellPlaces.Is(null), "places: Is");
            bool round = true;
            for (int tab = 0; tab < 4; tab++) if (ShellPlaces.TabOf(ShellPlaces.PlaceOfTab(tab)) != tab) round = false;
            T.Check(round, "places: tab and place go both ways");
            T.Check(ShellPlaces.TabOf("home") == -1 && ShellPlaces.TabOf("settings") == -1 && ShellPlaces.PlaceOfTab(4) == null && ShellPlaces.PlaceOfTab(-1) == null, "places: Home and Settings have no tab");
            T.Equal("Compose", ShellPlaces.Label("compose"), "places: label");
        }

        static void State()
        {
            string s = PlaceState.Make("tab", "2", "id", "abc", "empty", "", "semi", "a;b");
            T.Equal("2", PlaceState.Get(s, "tab"), "state: round trip of a number");
            T.Equal("abc", PlaceState.Get(s, "id"), "state: round trip of a text");
            T.Check(PlaceState.Get(s, "empty") == null, "state: an empty value is not kept");
            T.Equal("a,b", PlaceState.Get(s, "semi"), "state: a semicolon becomes a comma");
            T.Check(PlaceState.Get(null, "x") == null && PlaceState.Get("", "x") == null && PlaceState.Get(s, null) == null && PlaceState.Get(s, "nope") == null, "state: missing is null");
            T.Check(PlaceState.Make() == null && PlaceState.Make("a", "") == null, "state: nothing to keep is null");
        }

        static void Crumbs()
        {
            List<string> c = Breadcrumb.For("Contoso", "devices", "ignored");
            T.Check(c.Count == 2 && c[0] == "Contoso" && c[1] == "Devices", "crumb: tenant and page");
            c = Breadcrumb.For("Contoso", "sent", "Planned restart tonight");
            T.Check(c.Count == 3 && c[2] == "Planned restart tonight", "crumb: Sent adds the selected message");
            c = Breadcrumb.For("Contoso", "sent", null);
            T.Check(c.Count == 2, "crumb: no message selected");
            c = Breadcrumb.For(null, "home", null);
            T.Check(c[0] == "No tenant" && c[1] == "Home", "crumb: no tenant says so");
            c = Breadcrumb.For("Contoso", "sent", new string('x', 100));
            T.Check(c[2].Length == 40, "crumb: a long title is cut to 40 characters");
            T.Equal("Contoso › Sent › Planned", Breadcrumb.Text(Breadcrumb.For("Contoso", "sent", "Planned")), "crumb: text joins with the separator");
            T.Equal("Sent › Planned", Breadcrumb.Text(Breadcrumb.For("Contoso", "sent", "Planned"), 2), "crumb: the last parts");
            T.Equal("Planned", Breadcrumb.Text(Breadcrumb.For("Contoso", "sent", "Planned"), 0), "crumb: at least one part");
            T.Equal("", Breadcrumb.Text(null), "crumb: nothing is empty");
        }

        static void Fit()
        {
            int row;
            bool collapsed;
            SidebarFit.Fit(900, 1f, out row, out collapsed);
            T.Check(row == 40 && !collapsed, "sidebar: a tall window has 40 pixel rows and the tools");
            SidebarFit.Fit(500, 1f, out row, out collapsed);
            T.Check(row == 34 && !collapsed, "sidebar: a shorter one has 34 pixel rows");
            SidebarFit.Fit(420, 1f, out row, out collapsed);
            T.Check(collapsed, "sidebar: a short one folds the tools into one row");
            SidebarFit.Fit(900, 1.5f, out row, out collapsed);
            T.Check(row == 60 && !collapsed, "sidebar: rows follow the scale");
            T.Check(SidebarFit.Need(40, 8, 1f, true) > SidebarFit.Need(40, 6, 1f, false), "sidebar: tools and their label need room");

            T.Equal(TopBarFit.Full, TopBarFit.Mode(1200, 1f), "top bar: wide is full");
            T.Equal(TopBarFit.Compact, TopBarFit.Mode(800, 1f), "top bar: medium is compact");
            T.Equal(TopBarFit.Tight, TopBarFit.Mode(500, 1f), "top bar: narrow is tight");
            T.Equal(TopBarFit.Compact, TopBarFit.Mode(899, 1f), "top bar: 899 is compact");
            T.Equal(TopBarFit.Full, TopBarFit.Mode(900, 1f), "top bar: 900 is full");
            T.Equal(TopBarFit.Compact, TopBarFit.Mode(1349, 1.5f), "top bar: the limits follow the scale");
            T.Equal(TopBarFit.Full, TopBarFit.Mode(1350, 1.5f), "top bar: the full limit at 150 percent");
            T.Equal(3, TopBarFit.CrumbParts(TopBarFit.Full, 3), "top bar: full shows the whole path");
            T.Equal(2, TopBarFit.CrumbParts(TopBarFit.Compact, 3), "top bar: compact shows two parts");
            T.Equal(1, TopBarFit.CrumbParts(TopBarFit.Tight, 3), "top bar: tight shows one part");
            T.Equal(2, TopBarFit.CrumbParts(TopBarFit.Full, 2), "top bar: not more than there are");
            T.Check(TopBarFit.ShowTheme(TopBarFit.Compact) && !TopBarFit.ShowTheme(TopBarFit.Tight), "top bar: the theme button goes first");
        }

        static Sent Msg(string id, string title, int minutesAgo, bool read, int shown, int waiting, int failed, int hoursLeft)
        {
            Sent s = new Sent();
            s.ScriptId = id;
            s.Message = new Message();
            s.Message.Title = title;
            s.Message.ExpiresUtc = DateTime.UtcNow.AddHours(hoursLeft);
            s.CreatedUtc = DateTime.UtcNow.AddMinutes(-minutesAgo);
            s.ReceiptsRead = read;
            for (int i = 0; i < shown; i++) s.Receipts.Add(Rec(ResultKind.Shown));
            for (int i = 0; i < waiting; i++) s.Receipts.Add(Rec(ResultKind.Waiting));
            for (int i = 0; i < failed; i++) s.Receipts.Add(Rec(ResultKind.Failed));
            return s;
        }

        static Receipt Rec(ResultKind k)
        {
            Receipt r = new Receipt();
            r.DeviceId = Guid.NewGuid().ToString();
            r.DeviceName = "CONTOSO-" + r.DeviceId.Substring(0, 4);
            r.Result = k;
            return r;
        }

        static void Home()
        {
            DateTime now = DateTime.UtcNow.AddSeconds(5);
            List<Sent> list = new List<Sent>();
            list.Add(Msg("a", "Old one", 5000, true, 3, 0, 0, -100));
            list.Add(Msg("b", "Restart tonight", 30, true, 8, 4, 0, 5));
            list.Add(Msg("c", "Update the VPN", 90, true, 2, 1, 1, 5));
            list.Add(Msg("d", "Not read yet", 10, false, 0, 0, 0, 5));
            list.Add(Msg("e", "Expired but waiting", 200, true, 1, 9, 0, -2));
            list.Add(Msg("f", "Sixth", 4000, true, 1, 0, 0, 5));
            list.Add(Msg("g", "Withdrawn", 100, true, 1, 7, 0, 5));
            list[6].Withdrawn = true;

            HomeModel m = HomeModel.Build("Contoso", "admin@contoso.com", true, false, 120, list, now);
            T.Check(m.HasTenant && m.SignedIn && !m.Demo && m.Devices == 120 && m.SentCount == 7, "home: the basics");
            T.Equal(5, m.Recent.Count, "home: the five newest");
            T.Equal("d", m.Recent[0].ScriptId, "home: newest first");
            T.Equal("b", m.Recent[1].ScriptId, "home: then the next");
            T.Equal("Results not read yet", m.Recent[0].Summary, "home: a message without results says so");
            T.Equal(1, m.Recent[1].Tone, "home: waiting devices are a warning");
            T.Equal(2, m.Recent[2].Tone, "home: a failure wins over waiting");
            T.Equal(0, m.Recent[0].Tone, "home: nothing read is quiet");
            T.Check(m.Recent[1].Summary.Contains("waiting"), "home: the summary of the message");
            T.Equal("30 min ago", m.Recent[1].When, "home: when");
            T.Equal(5, m.WaitingDevices, "home: waiting counts skip expired, withdrawn and unread messages");
            T.Equal(2, m.Waiting.Count, "home: two messages with waiting devices");
            T.Equal("b", m.Waiting[0].ScriptId, "home: most waiting first");
            T.Equal(4, m.Waiting[0].Devices, "home: its count");
            T.Equal("Signed in as admin@contoso.com.", m.StateLine, "home: state line");

            HomeModel none = HomeModel.Build(null, null, false, false, -1, null, now);
            T.Check(!none.HasTenant && none.Recent.Count == 0 && none.Waiting.Count == 0 && none.SentCount == 0, "home: no tenant has nothing");
            T.Equal("No tenant yet. Add one to send messages.", none.StateLine, "home: no tenant line");
            T.Equal("Not signed in.", HomeModel.Build("Contoso", "", false, false, -1, new List<Sent>(), now).StateLine, "home: not signed in line");
            T.Check(HomeModel.Build("Contoso (demo)", "demo", true, true, 3, new List<Sent>(), now).Demo, "home: the demo flag");

            string sig = m.Signature;
            T.Equal(sig, HomeModel.Build("Contoso", "admin@contoso.com", true, false, 120, list, now).Signature, "home: the same data gives the same signature");
            list[1].Receipts.Add(Rec(ResultKind.Waiting));
            T.Check(sig != HomeModel.Build("Contoso", "admin@contoso.com", true, false, 120, list, now).Signature, "home: new results change the signature");
        }
    }
}
