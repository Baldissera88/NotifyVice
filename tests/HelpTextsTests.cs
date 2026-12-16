namespace NotifyVice.Tests
{
    using System;
    using System.Collections.Generic;

    public static class HelpTextsTests
    {
        public static void Run()
        {
            CliRows();
            Keys();
            Wording();
        }

        static bool Has(string[][] rows, string key)
        {
            foreach (string[] r in rows) if (r[0].IndexOf(key, StringComparison.Ordinal) >= 0) return true;
            return false;
        }

        static void CliRows()
        {
            foreach (string[] h in NotifyVice.Cli.Help)
                T.Check(Has(HelpTexts.CommandLine, h[0]), "the command line page has " + h[0]);
            T.Check(Has(HelpTexts.CommandLine, "--layout"), "the command line page has --layout");
            T.Check(Has(HelpTexts.CommandLine, "--shot"), "the command line page has --shot");
        }

        static void Keys()
        {
            T.Check(Has(HelpTexts.ShortcutsFor(true), "Alt+1"), "the new layout lists Alt+1");
            T.Check(Has(HelpTexts.ShortcutsFor(true), "Ctrl+B"), "the new layout lists Ctrl+B");
            T.Check(!Has(HelpTexts.ShortcutsFor(false), "Alt+1"), "the classic layout does not list Alt+1");
            foreach (string k in new string[] { "Ctrl+Enter", "Alt+Left", "Alt+Home", "Ctrl+Shift+C", "Ctrl+K", "F1" })
                T.Check(Has(HelpTexts.ShortcutsFor(false), k), "shortcuts list " + k);
            foreach (string[] r in HelpTexts.ShortcutsFor(true)) T.Check(r.Length == 2 && r[0].Length > 0 && r[1].Length > 0, "a shortcut row has a key and a text: " + r[0]);
        }

        static void Wording()
        {
            T.Check(HelpTexts.Privacy.Contains("GitHub") && HelpTexts.Privacy.Contains("Graph") && HelpTexts.Privacy.Contains("memory"), "privacy names GitHub, Graph and tokens in memory");
        }
    }
}
