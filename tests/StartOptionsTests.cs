namespace NotifyVice.Tests
{
    using System;
    using System.Net;

    public static class StartOptionsTests
    {
        public static void Run()
        {
            Gui();
            Parse();
            Sizes();
            Lost();
        }

        static string[] A(params string[] a)
        {
            return a;
        }

        static void Gui()
        {
            T.Check(StartOptions.IsGui(A()), "no arguments open the window");
            T.Check(StartOptions.IsGui(null), "null arguments open the window");
            T.Check(StartOptions.IsGui(A("--demo")), "--demo opens the window");
            T.Check(StartOptions.IsGui(A("/demo")), "/demo opens the window");
            T.Check(StartOptions.IsGui(A("/DEMO")), "/DEMO opens the window");
            T.Check(StartOptions.IsGui(A("--demo", "--theme", "dark", "--layout", "new", "--fold")), "window options open the window");
            T.Check(StartOptions.IsGui(A("--demo", "--shot", "a.png", "--size", "1280x840", "--page", "sent", "--select", "restart")), "shot options open the window");
            T.Check(StartOptions.IsGui(A("--theme=amber")), "--theme=value opens the window");
            T.Check(StartOptions.IsGui(A("--demo", "--x")), "an unknown option next to a window option opens the window");
            T.Check(!StartOptions.IsGui(A("--x")), "an unknown option alone is a command line error");
            T.Check(!StartOptions.IsGui(A("/test")), "/test is the command line");
            T.Check(!StartOptions.IsGui(A("/script", "a.ps1")), "/script is the command line");
            T.Check(!StartOptions.IsGui(A("--demo", "/test")), "a command line option wins over --demo");
            T.Check(!StartOptions.IsGui(A("/?")), "/? is the command line");
            T.Check(!StartOptions.IsGui(A("-h")), "-h is the command line");
            T.Check(!StartOptions.IsGui(A("--help")), "--help is the command line");
            T.Check(!StartOptions.IsGui(A("--apply-update", "a", "b", "c", "d")), "--apply-update is not the window");
            T.Check(StartOptions.IsApplyUpdate(A("--apply-update", "x")), "--apply-update is found first");
            T.Check(!StartOptions.IsApplyUpdate(A("--demo", "--apply-update")), "--apply-update counts only first");
        }

        static void Parse()
        {
            StartOptions o = StartOptions.Parse(A("/demo", "--theme", "synthwave", "--layout", "NEW", "--fold", "--shot", "x.png", "--size", "1000x700", "--page", "Settings", "--select", "Restart"));
            T.Check(o.Demo, "demo is read");
            T.Equal("Synthwave", o.Theme, "theme");
            T.Equal("new", o.Layout, "layout");
            T.Check(o.Fold, "fold");
            T.Equal("x.png", o.Shot, "shot");
            T.Check(o.HasSize && o.Width == 1000 && o.Height == 700, "size");
            T.Equal("settings", o.Page, "page");
            T.Equal("Restart", o.Select, "select");
            T.Equal(0, o.Notes.Count, "nothing is ignored");
            T.Equal("", o.Note, "no note");

            o = StartOptions.Parse(A("--demo", "--x", "--y"));
            T.Equal(2, o.Ignored.Count, "two options are ignored");
            T.Equal("NotifyVice ignored --x. NotifyVice ignored --y.", o.Note, "the note names each option");

            o = StartOptions.Parse(A("--theme", "pink", "--layout", "wide", "--size", "big", "--page", "nowhere"));
            T.Equal(null, o.Theme, "an unknown theme is not used");
            T.Equal(null, o.Layout, "an unknown layout is not used");
            T.Check(!o.HasSize, "a bad size is not used");
            T.Equal(null, o.Page, "an unknown page is not used");
            T.Equal(4, o.Notes.Count, "each bad value has a note");
            T.Check(o.Notes[0].StartsWith("NotifyVice ignored --theme"), "the note starts the same way: " + o.Notes[0]);

            o = StartOptions.Parse(A("--demo", "--shot"));
            T.Equal(null, o.Shot, "--shot without a file");
            T.Equal(1, o.Notes.Count, "--shot without a file has a note");

            o = StartOptions.Parse(A("--theme=Dark", "--page=about"));
            T.Equal("Dark", o.Theme, "--theme=value");
            T.Equal("about", o.Page, "--page=value");

            T.Equal("System", StartOptions.ThemeName("system"), "System is a theme name");
            foreach (string p in StartOptions.Pages) T.Check(StartOptions.Parse(A("--page", p)).Page == p, "page " + p);
            foreach (string c in Palettes.Choices) T.Equal(c, StartOptions.ThemeName(c.ToUpperInvariant()), "theme " + c);
        }

        static void Sizes()
        {
            int w, h;
            T.Check(StartOptions.ParseSize("1280x840", out w, out h) && w == 1280 && h == 840, "1280x840");
            T.Check(StartOptions.ParseSize(" 1400X900 ", out w, out h) && w == 1400 && h == 900, "capital X and spaces");
            T.Check(!StartOptions.ParseSize("1280", out w, out h), "no height");
            T.Check(!StartOptions.ParseSize("axb", out w, out h), "not numbers");
            T.Check(!StartOptions.ParseSize("-1280x840", out w, out h), "negative");
            T.Check(!StartOptions.ParseSize("100x100", out w, out h), "too small");
            T.Check(!StartOptions.ParseSize("90000x900", out w, out h), "too big");
            T.Check(!StartOptions.ParseSize("", out w, out h), "empty");
        }

        static void Lost()
        {
            T.Check(ConnectionLost.IsLost(new GraphException("Could not reach graph.microsoft.com: The remote name could not be resolved")), "Graph could not reach");
            T.Check(!ConnectionLost.IsLost(new GraphException("Forbidden", 403)), "a Graph answer is not a lost connection");
            T.Check(!ConnectionLost.IsLost(new InvalidOperationException("x")), "another error is not");
            T.Check(ConnectionLost.IsLost(new WebException("no network")), "a web error without a response");
            T.Check(ConnectionLost.IsLost(new TimeoutException()), "a timeout");
            T.Check(ConnectionLost.IsLost(new InvalidOperationException("outer", new TimeoutException())), "a timeout inside");
            T.Check(!ConnectionLost.IsLost(null), "null");
            T.Equal("No connection - showing what was read at 09:05.", ConnectionLost.Banner(new DateTime(2026, 12, 15, 9, 5, 30)), "banner");
            T.Check(ConnectionLost.Banner(null).StartsWith("No connection"), "banner with nothing read");
        }
    }
}
