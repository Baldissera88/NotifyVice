namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;

    // The places of the new layout, in the order of the sidebar. Settings is a place too, but it opens the Settings window.
    public static class ShellPlaces
    {
        public const string Home = "home", Compose = "compose", Devices = "devices", Sent = "sent", Activity = "activity", Settings = "settings";
        public static readonly string[] All = { Home, Compose, Devices, Sent, Activity, Settings };
        // The places that have a page of their own over the window (Alt+1 to Alt+5).
        public static readonly string[] Main = { Home, Compose, Devices, Sent, Activity };

        public static bool Is(string id)
        {
            return id != null && Array.IndexOf(All, id) >= 0;
        }

        public static string Label(string id)
        {
            switch (id)
            {
                case Home: return "Home";
                case Compose: return "Compose";
                case Devices: return "Devices";
                case Sent: return "Sent";
                case Activity: return "Activity";
                case Settings: return "Settings";
                default: return id ?? "";
            }
        }

        // The tab of the classic layout that holds the place, or -1 for Home and Settings.
        public static int TabOf(string id)
        {
            switch (id)
            {
                case Compose: return 0;
                case Devices: return 1;
                case Sent: return 2;
                case Activity: return 3;
                default: return -1;
            }
        }

        public static string PlaceOfTab(int tab)
        {
            switch (tab)
            {
                case 0: return Compose;
                case 1: return Devices;
                case 2: return Sent;
                case 3: return Activity;
                default: return null;
            }
        }
    }

    // The sidebar rows that are not places: tools that open their own window, Help and Fold.
    public static class ShellTools
    {
        public const string Test = "test", Brands = "brands", Tenants = "tenants", Tools = "tools", Help = "help", Fold = "fold";
    }

    // Which layout the window shows: the classic one, or the new one with a sidebar.
    public static class LayoutChoice
    {
        public const string Classic = "classic", New = "new";
        public const string PrefKey = "Layout";

        // "classic" / "new" / null (missing, empty or not known).
        public static string FromPolicy(IRegSource reg)
        {
            try { return Norm(NotifyPolicy.Text(reg, NotifyPolicy.Layout)); }
            catch (Exception) { return null; }
        }

        static string Norm(string s)
        {
            if (s == null) return null;
            s = s.Trim();
            if (string.Equals(s, Classic, StringComparison.OrdinalIgnoreCase)) return Classic;
            if (string.Equals(s, New, StringComparison.OrdinalIgnoreCase)) return New;
            return null;
        }

        // Screenshots (--shot with --layout) win; then the policy; then --layout for this run; then the saved choice; else classic.
        public static string Resolve(string policy, string pref, string cli, bool shot)
        {
            string c = Norm(cli);
            if (shot && c != null) return c;
            string p = Norm(policy);
            if (p != null) return p;
            if (c != null) return c;
            return Norm(pref) ?? Classic;
        }

        // The layout to switch to after the saved choice changed (a reset), or null when the window already shows it.
        public static string Picked(string now, string saved)
        {
            string want = Norm(saved) ?? Classic;
            return want == (Norm(now) ?? Classic) ? null : want;
        }

        public static bool CanSwitch(string policy)
        {
            return Norm(policy) == null;
        }

        public static string Normalized(string s)
        {
            return Norm(s);
        }
    }

    // The state a page keeps for Back: "key=value;key=value". Values have no semicolon.
    public static class PlaceState
    {
        public static string Get(string state, string key)
        {
            if (string.IsNullOrEmpty(state) || key == null) return null;
            foreach (string part in state.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq > 0 && string.Equals(part.Substring(0, eq), key, StringComparison.Ordinal))
                {
                    string v = part.Substring(eq + 1);
                    return v.Length == 0 ? null : v;
                }
            }
            return null;
        }

        public static string Make(params string[] keyValues)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i + 1 < keyValues.Length; i += 2)
            {
                if (string.IsNullOrEmpty(keyValues[i + 1])) continue;
                if (sb.Length > 0) sb.Append(';');
                sb.Append(keyValues[i]).Append('=').Append(keyValues[i + 1].Replace(';', ','));
            }
            return sb.Length == 0 ? null : sb.ToString();
        }
    }

    // When the sidebar folds to icons by itself.
    public static class ShellFold
    {
        public const int AutoBelow = 1000;

        public static bool ShouldFold(int clientWidth, bool saved, double scale)
        {
            return ShouldFold(clientWidth, saved, scale, false);
        }

        // openedNarrow: Ctrl+B opened the sidebar in a narrow window, for this session.
        public static bool ShouldFold(int clientWidth, bool saved, double scale, bool openedNarrow)
        {
            if (IsNarrow(clientWidth, scale)) return !openedNarrow;
            return saved;
        }

        public static bool IsNarrow(int clientWidth, double scale)
        {
            if (scale <= 0) scale = 1;
            return clientWidth < AutoBelow * scale;
        }
    }

    // How the sidebar fits the height of the window.
    public static class SidebarFit
    {
        public const int Places = 5, Tools = 3, Bottom = 3;

        // The rows of the list: the places, then the three tools, or one Tools row when they do not fit.
        public static void Fit(int height, float scale, out int rowH, out bool toolsCollapsed)
        {
            if (scale <= 0) scale = 1;
            toolsCollapsed = false;
            rowH = (int)Math.Round(40 * scale);
            if (Need(rowH, Places + Tools, scale, true) <= height) return;
            rowH = (int)Math.Round(34 * scale);
            if (Need(rowH, Places + Tools, scale, true) <= height) return;
            toolsCollapsed = true;
        }

        // The brand on top, the rows of the list, the label of the tools, and Settings, Help and Fold at the bottom.
        public static int Need(int rowH, int topRows, float scale, bool label)
        {
            return (int)Math.Round((14 + 28 + 14) * scale) + topRows * rowH + (label ? (int)Math.Round(26 * scale) : 0) + Bottom * rowH + (int)Math.Round(10 * scale);
        }
    }

    // How much of the top bar shows at a width.
    public static class TopBarFit
    {
        public const int Full = 0, Compact = 1, Tight = 2;

        public static int Mode(int width, float scale)
        {
            if (scale <= 0) scale = 1;
            if (width >= 900 * scale) return Full;
            if (width >= 640 * scale) return Compact;
            return Tight;
        }

        // How many parts of the breadcrumb show, the last ones.
        public static int CrumbParts(int mode, int total)
        {
            int max = mode == Full ? 3 : mode == Compact ? 2 : 1;
            return Math.Max(0, Math.Min(total, max));
        }

        // Refresh and Theme: Theme folds away first.
        public static bool ShowTheme(int mode)
        {
            return mode != Tight;
        }
    }

    // The keys of the new layout. System.Windows.Forms.Keys values, so this file needs no reference to Windows Forms.
    public static class ShellKeys
    {
        const int Control = 0x20000, Alt = 0x40000, Home = 0x24;
        const int K = 0x4B, P = 0x50, B = 0x42;

        // The place of Alt+1 to Alt+5 and Alt+Home, or null.
        public static string PlaceOf(int keyData)
        {
            if ((keyData & ~0xFFFF) != Alt) return null;
            int code = keyData & 0xFFFF;
            if (code == Home) return ShellPlaces.Home;
            if (code >= 0x31 && code <= 0x35) return ShellPlaces.Main[code - 0x31];
            return null;
        }

        // The key of the command palette: Ctrl+K or Ctrl+P.
        public static bool IsPalette(int keyData)
        {
            return keyData == (Control | K) || keyData == (Control | P);
        }

        // Ctrl+B folds the sidebar.
        public static bool IsFold(int keyData)
        {
            return keyData == (Control | B);
        }

        public static string Hint(string place)
        {
            switch (place)
            {
                case ShellPlaces.Home: return "Alt+1";
                case ShellPlaces.Compose: return "Alt+2";
                case ShellPlaces.Devices: return "Alt+3";
                case ShellPlaces.Sent: return "Alt+4";
                case ShellPlaces.Activity: return "Alt+5";
                default: return "";
            }
        }
    }

    // What the top bar says about where you are: tenant, page, and the selected message on Sent.
    public static class Breadcrumb
    {
        public const string Separator = " › ";
        public const int TitleMax = 40;

        public static List<string> For(string tenantLabel, string place, string messageTitle)
        {
            List<string> l = new List<string>();
            l.Add(string.IsNullOrEmpty(tenantLabel) ? "No tenant" : tenantLabel);
            l.Add(ShellPlaces.Label(place));
            if (place == ShellPlaces.Sent && !string.IsNullOrEmpty(messageTitle)) l.Add(Txt.Short(messageTitle, TitleMax));
            return l;
        }

        // The last count parts joined, such as "Sent > Planned restart".
        public static string Text(List<string> parts, int count)
        {
            if (parts == null || parts.Count == 0) return "";
            int n = Math.Max(1, Math.Min(count, parts.Count));
            string[] t = new string[n];
            for (int i = 0; i < n; i++) t[i] = parts[parts.Count - n + i];
            return string.Join(Separator, t);
        }

        public static string Text(List<string> parts)
        {
            return Text(parts, parts == null ? 0 : parts.Count);
        }
    }

    // One recent message on Home.
    public sealed class HomeSent
    {
        public string ScriptId = "", Title = "", When = "", Summary = "";
        // 0 quiet, 1 devices are waiting, 2 something failed.
        public int Tone;
    }

    // A message that still has devices waiting, on Home.
    public sealed class HomeWaiting
    {
        public string ScriptId = "", Title = "";
        public int Devices;
    }

    // What the Home page shows, read from the window.
    public sealed class HomeModel
    {
        public const int RecentMax = 5, WaitingMax = 4;
        public bool HasTenant, SignedIn, Demo;
        public string TenantLabel = "", Account = "";
        // -1 when the devices are not read yet.
        public int Devices = -1;
        public int SentCount, WaitingDevices;
        public readonly List<HomeSent> Recent = new List<HomeSent>();
        public readonly List<HomeWaiting> Waiting = new List<HomeWaiting>();

        public string StateLine
        {
            get
            {
                if (!HasTenant) return "No tenant yet. Add one to send messages.";
                if (!SignedIn) return "Not signed in.";
                return "Signed in" + (Account.Length > 0 ? " as " + Account : "") + ".";
            }
        }

        public static HomeModel Build(string tenantLabel, string account, bool signedIn, bool demo, int devices, IList<Sent> sent, DateTime nowUtc)
        {
            HomeModel m = new HomeModel();
            m.HasTenant = !string.IsNullOrEmpty(tenantLabel);
            m.TenantLabel = tenantLabel ?? "";
            m.Account = account ?? "";
            m.SignedIn = signedIn;
            m.Demo = demo;
            m.Devices = devices;
            if (sent == null) return m;
            m.SentCount = sent.Count;
            List<Sent> sorted = new List<Sent>(sent);
            sorted.Sort(delegate (Sent a, Sent b)
            {
                DateTime x = a.CreatedUtc.HasValue ? a.CreatedUtc.Value : DateTime.MinValue;
                DateTime y = b.CreatedUtc.HasValue ? b.CreatedUtc.Value : DateTime.MinValue;
                return y.CompareTo(x);
            });
            for (int i = 0; i < sorted.Count && m.Recent.Count < RecentMax; i++)
            {
                Sent s = sorted[i];
                HomeSent h = new HomeSent();
                h.ScriptId = s.ScriptId ?? "";
                h.Title = s.Title;
                h.When = Txt.Ago(s.CreatedUtc, nowUtc);
                h.Summary = s.ReceiptsRead ? s.Summary : "Results not read yet";
                if (s.ReceiptsRead) h.Tone = s.Count(ResultKind.Failed) > 0 ? 2 : s.Count(ResultKind.Waiting) > 0 ? 1 : 0;
                m.Recent.Add(h);
            }
            List<HomeWaiting> waiting = new List<HomeWaiting>();
            foreach (Sent s in sorted)
            {
                if (!s.ReceiptsRead || s.Withdrawn) continue;
                if (s.Message != null && s.Message.ExpiresUtc < nowUtc) continue;
                int n = s.Count(ResultKind.Waiting);
                if (n == 0) continue;
                HomeWaiting w = new HomeWaiting();
                w.ScriptId = s.ScriptId ?? "";
                w.Title = s.Title;
                w.Devices = n;
                waiting.Add(w);
                m.WaitingDevices += n;
            }
            waiting.Sort(delegate (HomeWaiting a, HomeWaiting b) { return b.Devices.CompareTo(a.Devices); });
            for (int i = 0; i < waiting.Count && i < WaitingMax; i++) m.Waiting.Add(waiting[i]);
            return m;
        }

        // A short text that changes when the page has to be drawn again.
        public string Signature
        {
            get
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                sb.Append(TenantLabel).Append('|').Append(Account).Append('|').Append(SignedIn ? 1 : 0).Append(Demo ? 1 : 0).Append('|')
                    .Append(Devices.ToString(CultureInfo.InvariantCulture)).Append('|').Append(SentCount.ToString(CultureInfo.InvariantCulture)).Append('|')
                    .Append(WaitingDevices.ToString(CultureInfo.InvariantCulture));
                foreach (HomeSent h in Recent) sb.Append('|').Append(h.ScriptId).Append(h.Summary).Append(h.When);
                return sb.ToString();
            }
        }
    }
}
