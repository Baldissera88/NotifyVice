namespace NotifyVice.Tests
{
    using System;
    using System.Collections.Generic;

    public static class PolicyTests
    {
        public static void Run()
        {
            MemoryRegistry reg = new MemoryRegistry();
            T.Check(!NotifyPolicy.IsOn(reg, NotifyPolicy.DisableUpdateCheck), "policy: off when not set");
            T.Check(NotifyPolicy.Text(reg, NotifyPolicy.Layout) == null, "policy: no text when not set");
            T.Equal(0, NotifyPolicy.Describe(reg).Count, "policy: nothing to describe");
            T.Check(NotifyPolicy.Text(null, NotifyPolicy.Layout) == null && !NotifyPolicy.IsOn(null, "x"), "policy: no registry means no policy");

            reg.Set(NotifyPolicy.Key, "DisableUpdateCheck", "1");
            reg.Set(NotifyPolicy.Key, "DisableUsageData", "0");
            reg.Set(NotifyPolicy.Key, "Layout", " New ");
            reg.Set(NotifyPolicy.Key, "SignInMethod", "DeviceCode");
            T.Check(NotifyPolicy.IsOn(reg, NotifyPolicy.DisableUpdateCheck), "policy: 1 is on");
            T.Check(!NotifyPolicy.IsOn(reg, NotifyPolicy.DisableUsageData), "policy: 0 is off");
            T.Equal("New", NotifyPolicy.Text(reg, NotifyPolicy.Layout), "policy: text is trimmed");
            T.Equal("DeviceCode", NotifyPolicy.Text(reg, NotifyPolicy.SignInMethod), "policy: sign-in method");

            reg.Set(NotifyPolicy.Key, "GraphClientId", "not a guid");
            T.Check(NotifyPolicy.ClientId(reg) == null, "policy: a client id that is not a GUID is ignored");
            reg.Set(NotifyPolicy.Key, "GraphClientId", "{D3590ED6-52B3-4102-AEFF-AAD2292AB01C}");
            T.Equal("d3590ed6-52b3-4102-aeff-aad2292ab01c", NotifyPolicy.ClientId(reg), "policy: a GUID client id");

            T.Equal(4, NotifyPolicy.Describe(reg).Count, "policy: one line for each value that is on or set");
            reg.Set(NotifyPolicy.Key, "DisableUsageData", "1");
            T.Equal(5, NotifyPolicy.Describe(reg).Count, "policy: five lines when all five are set");

            // An invalid value means not set, everywhere.
            MemoryRegistry bad = new MemoryRegistry();
            bad.Set(NotifyPolicy.Key, "Layout", "sideways");
            bad.Set(NotifyPolicy.Key, "SignInMethod", "carrier pigeon");
            T.Check(LayoutChoice.FromPolicy(bad) == null, "policy: an invalid layout is not set");
            T.Check(SignInMethods.Normalize(NotifyPolicy.Text(bad, NotifyPolicy.SignInMethod)) == null, "policy: an invalid sign-in method is not set");
            T.Equal(0, NotifyPolicy.Describe(bad).Count, "policy: invalid values are not described");
            bad.Set(NotifyPolicy.Key, "Layout", " NEW ");
            bad.Set(NotifyPolicy.Key, "SignInMethod", "code");
            List<string> good = NotifyPolicy.Describe(bad);
            T.Check(good.Count == 2 && good[0] == "The layout is set to new." && good[1] == "The sign-in method is set to DeviceCode.", "policy: valid values are described as the app reads them");

            reg.Set(@"HKLM\SYSTEM\CurrentControlSet\Control\MiniNT", "x", "1");
            T.Check(Array.IndexOf(reg.SubKeys(@"HKLM\SYSTEM\CurrentControlSet\Control"), "MiniNT") >= 0, "registry: sub keys");
            T.Check(reg.Value(@"HKLM\Nope", "x") == null, "registry: a missing key gives null");

            MemorySettingStore st = new MemorySettingStore();
            st.Set("A", "1");
            T.Equal("1", st.Get("a"), "store: names are not case sensitive");
            st.Set("A", null);
            T.Check(st.Get("A") == null, "store: null removes");
            T.Check(NotifyPolicy.Key == @"HKLM\SOFTWARE\Policies\NotifyVice", "policy key");
            T.Equal("NotifyVice", AppInfo.Name, "app name");
            T.Check(AppInfo.Version.Length > 0 && AppInfo.RepoUrl.EndsWith(AppInfo.Repo), "app info");
        }
    }
}
