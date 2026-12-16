namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using Microsoft.Win32;

    // Where policy and device facts are read from: the registry in the app, a fake in the tests. A path starts with HKLM or HKCU.
    public interface IRegSource
    {
        string[] SubKeys(string path);
        // The value as text, or null when the key or value is missing.
        string Value(string path, string name);
    }

    public sealed class LiveRegistry : IRegSource
    {
        static RegistryKey Open(string path)
        {
            int i = path.IndexOf('\\');
            string hive = i < 0 ? path : path.Substring(0, i);
            string sub = i < 0 ? "" : path.Substring(i + 1);
            RegistryKey root = hive.ToUpperInvariant() == "HKCU" ? Registry.CurrentUser : Registry.LocalMachine;
            if (sub.Length == 0) return root;
            return root.OpenSubKey(sub, false);
        }

        public string[] SubKeys(string path)
        {
            try
            {
                using (RegistryKey k = Open(path)) return k == null ? new string[0] : k.GetSubKeyNames();
            }
            catch (Exception) { return new string[0]; }
        }

        public string Value(string path, string name)
        {
            try
            {
                using (RegistryKey k = Open(path))
                {
                    object v = k == null ? null : k.GetValue(name);
                    return v == null ? null : Convert.ToString(v, CultureInfo.InvariantCulture);
                }
            }
            catch (Exception) { return null; }
        }
    }

    // A registry in memory for tests.
    public sealed class MemoryRegistry : IRegSource
    {
        readonly Dictionary<string, Dictionary<string, string>> keys = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        public void Set(string path, string name, string value)
        {
            Dictionary<string, string> k;
            if (!keys.TryGetValue(path, out k))
            {
                k = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                keys[path] = k;
            }
            k[name] = value;
        }

        public string[] SubKeys(string path)
        {
            string prefix = path.TrimEnd('\\') + "\\";
            List<string> list = new List<string>();
            foreach (string p in keys.Keys)
            {
                if (!p.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                string rest = p.Substring(prefix.Length);
                int i = rest.IndexOf('\\');
                string name = i < 0 ? rest : rest.Substring(0, i);
                if (name.Length > 0 && !list.Contains(name)) list.Add(name);
            }
            return list.ToArray();
        }

        public string Value(string path, string name)
        {
            Dictionary<string, string> k;
            string v;
            if (keys.TryGetValue(path, out k) && k.TryGetValue(name, out v)) return v;
            return null;
        }
    }

    // The policy NotifyVice reads from HKLM\SOFTWARE\Policies\NotifyVice. The ADMX files set these values.
    public static class NotifyPolicy
    {
        public const string Key = @"HKLM\SOFTWARE\Policies\NotifyVice";
        public const string DisableUpdateCheck = "DisableUpdateCheck";
        public const string DisableUsageData = "DisableUsageData";
        public const string Layout = "Layout";
        public const string SignInMethod = "SignInMethod";
        public const string GraphClientId = "GraphClientId";
        public const string CleanupDays = "CleanupDays";

        public static IRegSource Live = new LiveRegistry();

        // True when the value is 1 (or true).
        public static bool IsOn(IRegSource reg, string name)
        {
            string v = Text(reg, name);
            return v == "1" || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase);
        }

        // The value as trimmed text, or null when it is not set or empty.
        public static string Text(IRegSource reg, string name)
        {
            if (reg == null) return null;
            string v;
            try { v = reg.Value(Key, name); }
            catch (Exception) { return null; }
            if (v == null) return null;
            v = v.Trim();
            return v.Length == 0 ? null : v;
        }

        // The client ID the policy sets, or null when it is not set or is not a GUID.
        public static string ClientId(IRegSource reg)
        {
            string v = Text(reg, GraphClientId);
            Guid g;
            return v != null && Guid.TryParse(v, out g) ? g.ToString() : null;
        }

        // Plain lines about the policy values that are set, for Settings and Report a problem. Empty when none is.
        public static List<string> Describe(IRegSource reg)
        {
            List<string> lines = new List<string>();
            if (IsOn(reg, DisableUpdateCheck)) lines.Add("Update checks are turned off.");
            if (IsOn(reg, DisableUsageData)) lines.Add("Usage data is turned off.");
            // An invalid value is not set, the same as in the app.
            string layout = LayoutChoice.FromPolicy(reg);
            if (layout != null) lines.Add("The layout is set to " + layout + ".");
            string method = SignInMethods.Normalize(Text(reg, SignInMethod));
            if (method != null) lines.Add("The sign-in method is set to " + method + ".");
            if (ClientId(reg) != null) lines.Add("The sign-in app (client ID) is set.");
            int? days = Cleanup.PolicyDays(reg);
            if (days.HasValue) lines.Add(days.Value == 0 ? "The automatic clean-up of expired messages is off." : "Expired messages are cleaned up " + Txt.Plural(days.Value, "day", "days") + " after they expire.");
            return lines;
        }
    }
}
