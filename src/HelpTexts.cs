namespace NotifyVice
{
    using System;
    using System.Collections.Generic;

    // The texts of the Help pages: what NotifyVice is, what it sends, its keyboard shortcuts and its command line.
    public static class HelpTexts
    {
        public const string Blurb = "Sends messages to Windows devices in Intune: to all devices, to groups or to single devices, in one or more tenants. Shows which devices showed the message and which users confirmed it.";

        public const string Privacy = "Your messages go to Intune through Microsoft Graph, and nowhere else. NotifyVice keeps no server of its own. Sign-in tokens are kept in memory only, so you sign in again when you start it. " +
            "Tenants, brands and settings stay on this PC. It goes on the internet for updates, and for usage data only if you turn it on. For updates, NotifyVice asks GitHub for the latest version, and when you select Install it downloads that version from GitHub. " +
            "Update checks can be turned off under Settings > Updates. Anonymous usage data is off until you turn it on under Settings > Data and privacy: it holds the version, the Windows build and which features you used, and never message text, names of tenants, groups, devices or users. It sends a random install ID that is not linked to you, your PC or your tenant.";

        public static readonly string[][] Shortcuts =
        {
            new string[] { "Ctrl+Enter", "Send the message" },
            new string[] { "Ctrl+Shift+Enter", "Test the message on this PC" },
            new string[] { "F5", "Read devices and sent messages again" },
            new string[] { "Ctrl+F", "Search devices" },
            new string[] { "Ctrl+T", "Switch tenant" },
            new string[] { "Alt+Left / Alt+Right", "Back and Forward through the pages you have been on. The mouse back and forward buttons do the same" },
            new string[] { "Alt+Home", "Go to the start page" },
            new string[] { "Ctrl+Shift+C", "Copy the selected message and its results for a ticket" },
            new string[] { "Ctrl+K or Ctrl+P", "The command palette: find a page, an action or a setting by typing" },
            new string[] { "Ctrl+,", "Settings" },
            new string[] { "F1", "The Help menu" },
            new string[] { "Esc", "Clear the search, or close this page" }
        };

        // The shortcuts of the layout in use. The new layout has places on Alt+1 to Alt+5 and folds the sidebar on Ctrl+B.
        public static string[][] ShortcutsFor(bool newLayout)
        {
            if (!newLayout) return Shortcuts;
            List<string[]> list = new List<string[]>();
            foreach (string[] row in Shortcuts)
            {
                list.Add(row);
                if (row[0] == "Alt+Home")
                {
                    list.Add(new string[] { "Alt+1 to Alt+5", "Go to Home, Compose, Devices, Sent and Activity" });
                    list.Add(new string[] { "Ctrl+B", "Fold or unfold the sidebar" });
                }
            }
            return list.ToArray();
        }

        // Every way to start NotifyVice: the command line options, then the options of the window.
        public static readonly string[][] CommandLine = Build();

        static string[][] Build()
        {
            List<string[]> l = new List<string[]>();
            foreach (string[] row in Cli.Help) l.Add(row);
            return l.ToArray();
        }
    }
}
