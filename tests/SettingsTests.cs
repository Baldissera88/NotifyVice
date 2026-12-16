namespace NotifyVice.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;

    public static class SettingsTests
    {
        public static void Run()
        {
            Catalog();
            Changed();
            Search();
            Sources();
        }

        static void Catalog()
        {
            HashSet<string> ids = new HashSet<string>();
            foreach (SettingDef d in SettingsCatalog.All)
            {
                T.Check(ids.Add(d.Id), "setting id is unique: " + d.Id);
                T.Check(SettingsCatalog.Page(d.Page) != null, "setting " + d.Id + " is on a known page");
                T.Check(!string.IsNullOrEmpty(d.Summary), "setting " + d.Id + " has a description");
            }
            foreach (SettingPage p in SettingsCatalog.Pages)
                T.Check(SettingsCatalog.On(p.Id).Count > 0, "page " + p.Title + " has settings");
            T.Equal(SettingsCatalog.Appearance, SettingsCatalog.Remembered("nonsense"), "an unknown saved page opens Appearance");
            T.Equal(SettingsCatalog.Updates, SettingsCatalog.Remembered("updates"), "a saved page is remembered");
            // Every setting of the old Settings window is still there.
            string[] keys = { "Theme", "ExpiryHours", "AlsoAssign", "BrandFolder", "LogVicePath", "Layout", "ShellFold", "StartPage", "SignInMethod", "UpdateCheck" };
            foreach (string k in keys)
            {
                bool found = false;
                foreach (SettingDef d in SettingsCatalog.All) if (Array.IndexOf(d.Keys, k) >= 0) found = true;
                T.Check(found, "the value " + k + " is a setting");
            }
            T.Equal("Vice", SettingsCatalog.Find("theme").Defaults[0], "the theme default is the one the program uses");
            T.Equal("classic", SettingsCatalog.Find("layout").Defaults[0], "the default layout is classic");
        }

        static void Changed()
        {
            MemorySettingStore s = new MemorySettingStore();
            SettingDef ex = SettingsCatalog.Find("expiry");
            T.Check(!ex.Changed(s), "nothing saved is the default");
            s.Set("ExpiryHours", "24");
            T.Check(!ex.Changed(s), "the default saved is not a change");
            s.Set("ExpiryHours", "72");
            T.Check(ex.Changed(s), "another value is a change");
            SettingDef aa = SettingsCatalog.Find("alsoassign");
            s.Set("AlsoAssign", "false");
            T.Check(aa.Changed(s), "false counts as off, which is not the default on");
            s.Set("AlsoAssign", "1");
            T.Check(!aa.Changed(s), "1 is the default");
            s.Set("AlsoAssign", "0");
            T.Equal(2, SettingsCatalog.ChangedOn(SettingsCatalog.Messages, s).Count, "a changed value on the page is counted");
            T.Equal(2, SettingsCatalog.Reset(SettingsCatalog.Messages, s), "Reset removes both saved values of the page");
            T.Check(s.Get("ExpiryHours") == null && s.Get("AlsoAssign") == null, "the defaults apply again");
            s.Set("Layout", "new");
            T.Equal("new", s.Get("Layout"), "other pages are left alone");
            T.Check(SettingsCatalog.Find("layout").Changed(s), "the new layout is a change");
            T.Check(!SettingsCatalog.Find("brandfolder").Resettable, "a value with no default is never reset");
            T.Check(!SettingsCatalog.Resettable(SettingsCatalog.Branding), "the branding page has nothing to reset");
            T.Check(SettingsCatalog.Resettable(SettingsCatalog.Appearance), "the appearance page can be reset");
        }

        static void Search()
        {
            T.Check(SettingsCatalog.Search("").Count == 0, "an empty search finds nothing");
            List<SettingDef> hits = SettingsCatalog.Search("dark");
            T.Check(hits.Count > 0 && hits[0].Id == "theme", "dark finds the theme");
            hits = SettingsCatalog.Search("theme");
            T.Check(hits.Count > 0 && hits[0].Id == "theme", "the name comes first");
            T.Check(SettingsCatalog.Search("expiry hours").Count > 0, "the old name expiry hours is found");
            T.Check(SettingsCatalog.Search("assign").Count > 0, "assign is found");
            T.Check(SettingsCatalog.Search("brand folder teams onedrive").Count > 0, "brand folder is found from teams and onedrive");
            T.Check(SettingsCatalog.Search("client id app registration").Count > 0, "client id is found");
            T.Check(SettingsCatalog.Search("browser code sign in").Count > 0, "sign-in method is found");
            T.Check(SettingsCatalog.Search("zzzzqq").Count == 0, "no match");
            List<KeyValuePair<string, string>> pairs = SettingsCatalog.SearchPairs("dark");
            T.Check(pairs.Count > 0 && pairs[0].Key == SettingsCatalog.Appearance && pairs[0].Value == "Theme", "search pairs are a page id and a title");
            T.Equal(0, SettingsCatalog.SearchPairs("").Count, "an empty search has no pairs");
        }

        // Every value the catalog names is read or written somewhere else in the program.
        static void Sources()
        {
            string dir = Directory.Exists("src") ? "src" : Path.Combine("..", "src");
            Dictionary<string, string> files = new Dictionary<string, string>();
            foreach (string f in Directory.GetFiles(dir, "*.cs")) if (Path.GetFileName(f) != "SettingsCatalog.cs") files[f] = File.ReadAllText(f);
            foreach (SettingDef d in SettingsCatalog.All)
            {
                foreach (string k in d.Keys)
                {
                    bool used = false;
                    foreach (string text in files.Values) if (text.Contains("\"" + k + "\"")) { used = true; break; }
                    T.Check(used, "the value " + k + " is used in the source");
                }
            }
        }
    }
}
