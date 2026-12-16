namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Windows.Forms;

    // Where one part of the window asks another part for something without knowing it. The main window sets each member;
    // a member that is null means the row or button is hidden.
    public static class AppHooks
    {
        public static Func<string> UpdateStatus;
        public static Action<IWin32Window> CheckNow, WhatsNew;
        public static Func<bool> UsageOn;
        public static Action<bool> SetUsage;
        public static Action UsageAsked;
        public static Action<IWin32Window> UsageWhatIsSent;
        public static Func<string> CurrentLayout;
        public static Action<string> SetLayout;
        public static Action<IWin32Window> ManageTenants;
        // (query) -> (page id, title)
        public static Func<string, List<KeyValuePair<string, string>>> SearchSettings;
        public static Action<IWin32Window, string> OpenSettingsPage;
    }
}
