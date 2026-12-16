namespace NotifyVice.Tests
{
    using System;
    using System.Collections.Generic;

    public static class CommandSearchTests
    {
        static CommandEntry E(string group, string title, string detail, string keywords)
        {
            CommandEntry e = new CommandEntry();
            e.Group = group;
            e.Title = title;
            e.Detail = detail;
            e.Keywords = keywords;
            return e;
        }

        static List<CommandEntry> Sample()
        {
            List<CommandEntry> l = new List<CommandEntry>();
            l.Add(E(CommandGroups.GoTo, "Home", "Where NotifyVice stands", "start"));
            l.Add(E(CommandGroups.GoTo, "Compose", "Write a message", "new message"));
            l.Add(E(CommandGroups.GoTo, "Devices", "The Windows devices", "computers"));
            l.Add(E(CommandGroups.GoTo, "Sent", "The messages sent", "results"));
            l.Add(E(CommandGroups.GoTo, "Activity", "What was created", "log"));
            l.Add(E(CommandGroups.GoTo, "Settings", "Appearance and more", "options"));
            l.Add(E(CommandGroups.Actions, "New message", "Start again", "write draft"));
            l.Add(E(CommandGroups.Actions, "Send", "Send the message", "deliver"));
            l.Add(E(CommandGroups.Actions, "Test on this PC", "Show it here", "preview"));
            l.Add(E(CommandGroups.Actions, "Refresh", "Read again", "reload"));
            l.Add(E(CommandGroups.Actions, "Copy for ticket", "A summary", "support"));
            l.Add(E(CommandGroups.Actions, "Manage brands", "Icons and banners", "logo"));
            l.Add(E(CommandGroups.Actions, "Theme: Dark", "Change the colours", "colour"));
            l.Add(E(CommandGroups.Sent, "Planned restart tonight", "All devices", "contoso it"));
            l.Add(E(CommandGroups.Sent, "Update the VPN client", "Groups", "network"));
            l.Add(E(CommandGroups.Sent, "Welcome to Fabrikam", "Selected devices", ""));
            l.Add(E(CommandGroups.Sent, "Phone numbers changed", "All devices", ""));
            return l;
        }

        public static void Run()
        {
            T.Equal(2, CommandSearch.Words("  Test  PC ").Length, "palette words: split on spaces");
            T.Equal("test", CommandSearch.Words("  Test  PC ")[0], "palette words: lower case");
            T.Equal(0, CommandSearch.Words(null).Length, "palette words: null is none");

            CommandEntry t = E("A", "Test on this PC", "Show it here", "preview");
            T.Check(CommandSearch.Score("test", t) > CommandSearch.Score("this", t), "palette score: a prefix beats the start of a later word");
            T.Check(CommandSearch.Score("this", t) > CommandSearch.Score("est", t), "palette score: the start of a word beats the inside of one");
            T.Check(CommandSearch.Score("est", t) > CommandSearch.Score("preview", t), "palette score: the title beats the keywords");
            T.Check(CommandSearch.Score("preview", t) > CommandSearch.Score("here", t) - 100 && CommandSearch.Score("preview", t) > 0, "palette score: keywords count");
            T.Check(CommandSearch.Score("xyz", t) < 0, "palette score: a word that is nowhere does not match");
            T.Check(CommandSearch.Score("test zzz", t) < 0, "palette score: every word is needed");
            T.Check(CommandSearch.Score("test pc", t) > 0, "palette score: words in any place of the title");
            T.Check(CommandSearch.Score("tot", t) > 0, "palette score: first letters of the words");
            T.Check(CommandSearch.Score("q", t) < 0 && CommandSearch.Score("tzz", t) < 0, "palette score: first letters need to match in order");
            T.Equal(0, CommandSearch.Score("", t), "palette score: nothing typed is 0");
            T.Check(CommandSearch.Score("send", E("A", "Send", "", "")) > CommandSearch.Score("send", E("A", "Send again to waiting devices", "", "")), "palette score: the exact and shorter title wins");

            List<CommandEntry> all = Sample();
            List<CommandEntry> r = CommandSearch.Search("send", all, 12);
            T.Check(r.Count > 0 && r[0].Title == "Send", "palette search: the exact title is first");
            r = CommandSearch.Search("set", all, 12);
            T.Check(r.Count > 0 && r[0].Title == "Settings", "palette search: a prefix finds Settings");
            r = CommandSearch.Search("copy tick", all, 12);
            T.Check(r.Count == 1 && r[0].Title == "Copy for ticket", "palette search: two words");
            r = CommandSearch.Search("cft", all, 12);
            T.Check(r.Count > 0 && r[0].Title == "Copy for ticket", "palette search: initials");
            r = CommandSearch.Search("restart", all, 12);
            T.Check(r.Count == 1 && r[0].Group == CommandGroups.Sent, "palette search: a sent message by its title");
            r = CommandSearch.Search("contoso", all, 12);
            T.Check(r.Count == 1 && r[0].Title == "Planned restart tonight", "palette search: a sent message by its keywords");
            r = CommandSearch.Search("zzzz", all, 12);
            T.Equal(0, r.Count, "palette search: nothing found");
            r = CommandSearch.Search("devices", all, 12);
            T.Equal("Devices", r[0].Title, "palette search: the title beats a detail");
            r = CommandSearch.Search("windows", all, 12);
            T.Check(r.Count == 1 && r[0].Title == "Devices", "palette search: details are found too");

            r = CommandSearch.Search("me", all, 3);
            T.Equal(3, r.Count, "palette search: at most max");
            T.Equal(0, CommandSearch.Search("me", all, 0).Count + CommandSearch.Search("me", null, 5).Count, "palette search: no room or no entries");

            // Grouping: the group with the best entry first, entries of a group together.
            r = CommandSearch.Search("message", all, 12);
            bool together = true;
            string last = null;
            List<string> seen = new List<string>();
            foreach (CommandEntry e in r)
            {
                if (e.Group != last)
                {
                    if (seen.Contains(e.Group)) together = false;
                    seen.Add(e.Group);
                    last = e.Group;
                }
            }
            T.Check(r.Count > 2 && together, "palette search: results are put together by group");
            T.Equal(CommandGroups.Actions, r[0].Group, "palette search: the group of the best entry is first");

            // A weak keyword match does not crowd out a strong title match.
            List<CommandEntry> mix = new List<CommandEntry>();
            mix.Add(E(CommandGroups.Actions, "Refresh", "", "reload"));
            mix.Add(E(CommandGroups.Actions, "Something else", "", "refresh refresh"));
            r = CommandSearch.Search("refresh", mix, 12);
            T.Check(r.Count >= 1 && r[0].Title == "Refresh", "palette search: the title match is first");

            // Disabled entries are never shown, and Found entries are offered even when the words are not in them.
            all[7].Enabled = false;
            r = CommandSearch.Search("send", all, 12);
            bool hasSend = false;
            foreach (CommandEntry e in r) if (e.Title == "Send") hasSend = true;
            T.Check(!hasSend, "palette search: a disabled entry is hidden");
            all[7].Enabled = true;
            CommandEntry found = E(CommandGroups.Settings, "Expiry hours", "Settings", "");
            found.Found = 1;
            all.Add(found);
            r = CommandSearch.Search("lifetime", all, 12);
            T.Check(r.Count == 1 && r[0] == found, "palette search: a setting that a search of its own found is offered");
            r = CommandSearch.Search("theme", all, 12);
            T.Check(r.Count > 0 && r[0].Title == "Theme: Dark", "palette search: a title match is above it");

            // Nothing typed: the first few of each group, in order.
            all = Sample();
            all.Add(found);
            r = CommandSearch.Search("", all, 12);
            T.Equal(12, r.Count, "palette empty: fills the room");
            T.Equal("Home", r[0].Title, "palette empty: places first");
            int places = 0, actions = 0, sent = 0, settings = 0;
            foreach (CommandEntry e in r)
            {
                if (e.Group == CommandGroups.GoTo) places++;
                if (e.Group == CommandGroups.Actions) actions++;
                if (e.Group == CommandGroups.Sent) sent++;
                if (e.Group == CommandGroups.Settings) settings++;
            }
            T.Check(places == 5 && actions == 4 && sent == 3 && settings == 0, "palette empty: 5 places, 4 actions, 3 messages and no settings");
            r = CommandSearch.Search("", all, 6);
            T.Equal(6, r.Count, "palette empty: not more than max");
            T.Check(r[r.Count - 1].Group == CommandGroups.GoTo || r[r.Count - 1].Group == CommandGroups.Actions, "palette empty: the room goes to the first groups");
            T.Check(CommandGroups.Order(CommandGroups.GoTo) < CommandGroups.Order(CommandGroups.Actions) && CommandGroups.Order(CommandGroups.Actions) < CommandGroups.Order(CommandGroups.Sent) && CommandGroups.Order(CommandGroups.Sent) < CommandGroups.Order(CommandGroups.Settings), "palette groups: order");
            T.Equal(0, CommandGroups.EmptyLimit(CommandGroups.Settings), "palette groups: settings only show for a search");

            T.Check(CommandSearch.InInitials("copy for ticket", "cft") && !CommandSearch.InInitials("copy for ticket", "ctf") && CommandSearch.InInitials("test on this pc", "tot"), "palette initials");
        }
    }
}
