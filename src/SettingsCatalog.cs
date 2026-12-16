namespace NotifyVice
{
    using System;
    using System.Collections.Generic;

    // One subject of the Settings window.
    public sealed class SettingPage
    {
        public string Id, Title, Summary;
    }

    // One setting as Settings shows and finds it.
    public sealed class SettingDef
    {
        public string Id, Page, Title, Summary, More, Keywords;
        // The title of the row when it differs from the title of the setting.
        public string Row;
        // The values under HKCU\Software\NotifyVice and what each is when nothing is saved. Only settings with
        // defaults get the changed mark and are reset. Customers, sign-ins and Your storage have none.
        public string[] Keys = new string[0];
        public string[] Defaults = new string[0];
        // Reset saves the default instead of removing the value, for a value whose absence would mean something else.
        public bool WriteDefault;

        public bool Resettable
        {
            get { return Keys.Length > 0 && Defaults.Length == Keys.Length; }
        }

        public bool Changed(ISettingStore s)
        {
            if (!Resettable || s == null) return false;
            for (int i = 0; i < Keys.Length; i++)
            {
                if (!Same(s.Get(Keys[i]), Defaults[i])) return true;
            }
            return false;
        }

        // Removes the saved values, so the defaults apply again.
        public int Reset(ISettingStore s)
        {
            if (!Resettable || s == null) return 0;
            int n = 0;
            for (int i = 0; i < Keys.Length; i++)
            {
                string cur = s.Get(Keys[i]);
                if (WriteDefault)
                {
                    if (cur != null && string.Equals(cur.Trim(), Defaults[i], StringComparison.OrdinalIgnoreCase)) continue;
                    s.Set(Keys[i], Defaults[i]);
                    n++;
                    continue;
                }
                if (cur == null) continue;
                s.Set(Keys[i], null);
                n++;
            }
            return n;
        }

        // Nothing saved is the default. Yes and no are kept as 1 and 0, and some older values as true and false.
        static bool Same(string value, string fallback)
        {
            if (value == null) return true;
            string v = value.Trim();
            if (fallback == "1" || fallback == "0")
            {
                bool on = v == "1" || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase);
                bool off = v == "0" || string.Equals(v, "false", StringComparison.OrdinalIgnoreCase);
                if (on || off) return on == (fallback == "1");
            }
            return string.Equals(v, fallback, StringComparison.OrdinalIgnoreCase);
        }
    }

    // The subjects of the Settings window and every setting on them, in the order they are shown.
    public static class SettingsCatalog
    {
        public const string Appearance = "appearance", General = "general", Messages = "messages", SignIn = "signin", Branding = "branding",
            LogVice = "logvice", Updates = "updates", Data = "data", Needs = "needs";

        // The subject Settings opened on last.
        public const string LastPagePref = "SettingsPage";

        public static readonly SettingPage[] Pages =
        {
            P(Appearance, "Appearance", "The theme and the layout of the window."),
            P(General, "General", "What NotifyVice does when it opens."),
            P(Messages, "New messages", "What a new message starts with."),
            P(SignIn, "Sign-in", "How you sign in, and the tenants you send to."),
            P(Branding, "Branding", "Where the brands of the team are kept."),
            P(LogVice, "LogVice", "Where LogVice is, for the Open in LogVice button."),
            P(Updates, "Updates", "The version you have and the newest on GitHub."),
            P(Data, "Data and privacy", "What NotifyVice keeps on this PC and what it sends."),
            P(Needs, "What you need", "The rights and licences that sending messages needs."),
        };

        public static readonly SettingDef[] All =
        {
            Keep(D("theme", Appearance, "Theme", "The colours of NotifyVice.",
                "Vice is the default. System follows the Windows app mode. Terminal and Amber have square corners and show numbers in a monospace font. The same themes as LogVice and TrackVice.",
                "theme colour color dark light vice terminal amber synthwave appearance", "Theme", Palettes.Default)),
            D("layout", Appearance, "Layout", "Classic has tabs. New has a sidebar and a command palette.",
                "You can also switch under Help. A policy can fix the layout for everyone.",
                "layout new classic sidebar tabs", "Layout", "classic"),
            D("shellfold", Appearance, "Start with the sidebar folded", "Only for the new layout. The sidebar shows its icons only.",
                "Ctrl+B folds and unfolds it.", "sidebar fold narrow icons", "ShellFold", "0"),

            D("startpage", General, "Show the start page when NotifyVice opens", "The start page has the first steps and the newest news.", null,
                "welcome start page home", "StartPage", "1"),

            D("expiry", Messages, "Show for", "How long a new message is shown by default. Devices that get it later do not show it.", null,
                "expiry hours days expire until how long", "ExpiryHours", "24"),
            D("alsoassign", Messages, "Also reach devices that are off", "When a message to groups or all devices is sent now, also assign it to run once, so devices that are off show it when they check in.", null,
                "assign check-in off devices later", "AlsoAssign", "1"),
            D("cleanup", Messages, "Clean up expired messages", "Delete a message from Intune this many days after it expires. Off keeps every message until you delete it.",
                "Only messages that NotifyVice sent, in the tenant you are signed in to. NotifyVice reads the results a last time and keeps them on this PC, so the message stays in the Sent list. Every deletion is written to the activity log. A policy can fix the number of days.",
                "cleanup clean up delete expired remediation old automatic days intune", "CleanupDays", "7"),

            D("signinmethod", SignIn, "Sign in with", "The browser opens the Microsoft sign-in page. A code is typed on microsoft.com/devicelogin from any device.",
                "NotifyVice falls back to the code if the browser cannot be used. Tokens are kept in memory only. A policy can fix the method.",
                "browser code device code sign in login authenticate", "SignInMethod", "Browser"),
            D("tenants", SignIn, "Tenants", "The tenants you send to, and the sign-in app of each.", null,
                "tenant add remove manage customer"),
            D("clientid", SignIn, "Sign-in app (client ID)", "NotifyVice signs in with the Microsoft Graph Command Line Tools app unless a tenant has its own.",
                "To use your own app registration, add its client ID to the tenant. A policy can set one client ID for every tenant.",
                "client id app registration application consent graph policy"),

            D("brandfolder", Branding, "Brand folder", "Where brands are kept.", "Choose a synced Teams or OneDrive folder to share the brands with the team.",
                "brand folder teams onedrive share icon banner sender", "BrandFolder", null),

            D("logvice", LogVice, "LogVice", "Where LogVice is.", "NotifyVice looks for the LogVice MSI install, App Paths and LogVice.exe next to NotifyVice.exe.",
                "log viewer browse locate path", "LogVicePath", null),

            D("updatecheck", Updates, "Check for updates", "Every few hours while NotifyVice is open, it asks GitHub for the latest release.",
                "Nothing about you or your tenants is sent. Administrators can turn it off for everyone with the DWORD DisableUpdateCheck = 1 under HKLM\\SOFTWARE\\Policies\\NotifyVice.",
                "github version release automatic", "UpdateCheck", "1"),
            D("version", Updates, "Version", "The version you have and whether a newer one is out.", null, "check now about whats new release notes"),

            D("usage", Data, "Send anonymous usage data", "Off until you turn it on. Once a day it sends the version and which features you used.",
                "Never message text or names of tenants, groups, devices or users. A random install ID that is not linked to you, your PC or your tenant is sent. Administrators can turn it off for everyone with the DWORD DisableUsageData = 1.",
                "telemetry analytics statistics privacy application insights"),
            D("settingsfile", Data, "Where settings are stored", "In the registry, for your Windows user only.", null, "registry hkcu tenants"),
            D("activitylog", Data, "Activity log", "Everything NotifyVice creates, sends and deletes, with who did it, in the CMTrace format.",
                "A copy of each sent message and its devices is kept in the Sent folder next to it.", "cmtrace history audit folder sent"),
            D("policies", Data, "Policies", "What your organization has set for NotifyVice.", null, "policy gpo admx organization managed locked"),

            D("needspermissions", Needs, "Microsoft Graph permissions", "Delegated permissions, asked for when you sign in.", null,
                "permissions scopes consent graph rights"),
            D("needsrole", Needs, "An Intune role", "A role that can create and assign remediations and run them on devices.", "Without it, Graph answers Access denied.",
                "role rbac intune administrator rights remediation"),
            D("needslicences", Needs, "Licences", "Remediations need Windows Enterprise or Education E3 or E5, Microsoft 365 F3, or Windows 365 Enterprise on the devices.",
                "Messages reach only Windows devices that Intune manages.", "license licence e3 e5 f3 windows 365 enterprise"),
        };

        static SettingPage P(string id, string title, string summary)
        {
            SettingPage p = new SettingPage();
            p.Id = id;
            p.Title = title;
            p.Summary = summary;
            return p;
        }

        // keyDefault holds pairs of a key and its default. A null default means the value has none, so it is not reset.
        // Reset saves the default of this setting instead of removing it.
        static SettingDef Keep(SettingDef d)
        {
            d.WriteDefault = true;
            return d;
        }

        static SettingDef D(string id, string page, string title, string summary, string more, string keywords, params string[] keyDefault)
        {
            SettingDef d = new SettingDef();
            d.Id = id;
            d.Page = page;
            d.Title = title;
            d.Summary = summary;
            d.More = more;
            d.Keywords = keywords;
            List<string> keys = new List<string>(), defaults = new List<string>();
            for (int i = 0; i + 1 < keyDefault.Length; i += 2)
            {
                keys.Add(keyDefault[i]);
                if (keyDefault[i + 1] != null) defaults.Add(keyDefault[i + 1]);
            }
            d.Keys = keys.ToArray();
            d.Defaults = defaults.ToArray();
            return d;
        }

        static SettingDef Row(SettingDef d, string row)
        {
            d.Row = row;
            return d;
        }

        public static SettingPage Page(string id)
        {
            foreach (SettingPage p in Pages) if (string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase)) return p;
            return null;
        }

        public static SettingDef Find(string id)
        {
            foreach (SettingDef d in All) if (d.Id == id) return d;
            return null;
        }

        public static List<SettingDef> On(string page)
        {
            List<SettingDef> l = new List<SettingDef>();
            foreach (SettingDef d in All) if (d.Page == page) l.Add(d);
            return l;
        }

        // The saved subject, or General when none is saved or it is not known any more.
        public static string Remembered(string stored)
        {
            SettingPage p = Page(stored);
            return p != null ? p.Id : Appearance;
        }

        public static bool Resettable(string page)
        {
            foreach (SettingDef d in On(page)) if (d.Resettable) return true;
            return false;
        }

        public static List<SettingDef> ChangedOn(string page, ISettingStore s)
        {
            List<SettingDef> l = new List<SettingDef>();
            foreach (SettingDef d in On(page)) if (d.Changed(s)) l.Add(d);
            return l;
        }

        // Puts back the defaults of one subject. Returns how many saved values were removed.
        public static int Reset(string page, ISettingStore s)
        {
            int n = 0;
            foreach (SettingDef d in On(page)) n += d.Reset(s);
            return n;
        }

        // Settings whose name, description or subject has every word of the text. Names that match come first.
        public static List<SettingDef> Search(string text)
        {
            List<SettingDef> hits = new List<SettingDef>();
            string q = (text ?? "").Trim().ToLowerInvariant();
            if (q.Length == 0) return hits;
            string[] words = q.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            List<int> ranks = new List<int>();
            foreach (SettingDef d in All)
            {
                string title = d.Title.ToLowerInvariant();
                SettingPage p = Page(d.Page);
                string all = title + " " + (d.Summary ?? "") + " " + (d.More ?? "") + " " + (d.Keywords ?? "") + " " + (p != null ? p.Title : "");
                all = all.ToLowerInvariant();
                bool every = true, inTitle = true;
                foreach (string w in words)
                {
                    if (all.IndexOf(w, StringComparison.Ordinal) < 0) every = false;
                    if (title.IndexOf(w, StringComparison.Ordinal) < 0) inTitle = false;
                }
                if (!every) continue;
                int rank = title == q ? 0 : title.StartsWith(q, StringComparison.Ordinal) ? 1 : inTitle ? 2 : 3;
                int at = 0;
                while (at < hits.Count && ranks[at] <= rank) at++;
                hits.Insert(at, d);
                ranks.Insert(at, rank);
            }
            return hits;
        }
        // (page id, title) of the settings that match, for the command palette.
        public static List<KeyValuePair<string, string>> SearchPairs(string q)
        {
            List<KeyValuePair<string, string>> l = new List<KeyValuePair<string, string>>();
            foreach (SettingDef d in Search(q)) l.Add(new KeyValuePair<string, string>(d.Page, d.Title));
            return l;
        }
    }
}
