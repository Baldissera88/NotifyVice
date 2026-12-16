namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;

    // Which messages can be cleaned up, and how many days the setting waits. No screen code here.
    // Clean-up deletes remediations in the customer's Intune, so every rule below is strict: only what NotifyVice made,
    // only when its expiry is known, and only after it has expired.
    public static class Cleanup
    {
        public const string PrefKey = "CleanupDays";
        public const int DefaultDays = 7;
        public const int MaxPolicyDays = 365;
        // Off, then the days after a message expires that Settings offers.
        public static readonly int[] Choices = { 0, 3, 7, 14, 30 };

        // The days the policy sets: 0 is off. Null when the policy is not set or is not a number from 0 to 365.
        public static int? PolicyDays(IRegSource reg)
        {
            return Parse(NotifyPolicy.Text(reg, NotifyPolicy.CleanupDays), MaxPolicyDays);
        }

        // The days that apply: the policy, else the saved choice, else 7. 0 is off.
        public static int Days(ISettingStore store, IRegSource policy)
        {
            int? p = PolicyDays(policy);
            if (p.HasValue) return p.Value;
            int? v = Parse(store != null ? store.Get(PrefKey) : null, 30);
            if (v.HasValue && Array.IndexOf(Choices, v.Value) >= 0) return v.Value;
            return DefaultDays;
        }

        static int? Parse(string text, int max)
        {
            if (text == null) return null;
            int n;
            if (!int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out n)) return null;
            return n >= 0 && n <= max ? (int?)n : null;
        }

        // True for a remediation that NotifyVice made and that is still in Intune.
        public static bool IsOurs(Sent s)
        {
            return s != null && !s.Deleted && !string.IsNullOrEmpty(s.ScriptId) && Meta.IsOurs(s.Publisher, s.DisplayName);
        }

        // When the message expired, or null when that is not known: the data NotifyVice wrote in the description is missing.
        public static DateTime? ExpiresOf(Sent s)
        {
            if (s == null || s.Message == null || !Meta.HasData(s)) return null;
            return s.Message.ExpiresUtc;
        }

        public static bool IsExpired(Sent s, DateTime nowUtc)
        {
            DateTime? e = ExpiresOf(s);
            return IsOurs(s) && e.HasValue && e.Value < nowUtc;
        }

        // Expired more than the days ago. Zero days or fewer is never due, so Off deletes nothing.
        public static bool IsDue(Sent s, int days, DateTime nowUtc)
        {
            if (days <= 0) return false;
            DateTime? e = ExpiresOf(s);
            return IsOurs(s) && e.HasValue && e.Value.AddDays(days) < nowUtc;
        }

        // The messages the Clean up expired window lists: expired, oldest expiry first.
        public static List<Sent> Expired(IEnumerable<Sent> list, DateTime nowUtc)
        {
            List<Sent> r = new List<Sent>();
            if (list != null) foreach (Sent s in list) if (IsExpired(s, nowUtc)) r.Add(s);
            Order(r);
            return r;
        }

        // The messages the automatic clean-up deletes. Nothing when the setting is Off.
        public static List<Sent> Due(IEnumerable<Sent> list, int days, DateTime nowUtc)
        {
            List<Sent> r = new List<Sent>();
            if (list != null) foreach (Sent s in list) if (IsDue(s, days, nowUtc)) r.Add(s);
            Order(r);
            return r;
        }

        static void Order(List<Sent> list)
        {
            list.Sort(delegate (Sent a, Sent b) { return Nullable.Compare(ExpiresOf(a), ExpiresOf(b)); });
        }

        public static string DeletedText(int n)
        {
            return "Deleted " + Txt.Plural(n, "expired message", "expired messages") + " from Intune.";
        }

        public static string CleanedText(int n)
        {
            return "Cleaned up " + Txt.Plural(n, "expired message", "expired messages") + " from Intune.";
        }
    }

    // What a clean-up did.
    public sealed class CleanupResult
    {
        // The remediation IDs that were deleted.
        public readonly List<string> Deleted = new List<string>();
        // The deleted remediations whose copy on this PC could not be marked as deleted, so the Sent list may not show them.
        public readonly List<string> NotMarked = new List<string>();
        // The reason for each remediation that was kept, by remediation ID.
        public readonly Dictionary<string, string> Failed = new Dictionary<string, string>();
    }
}
