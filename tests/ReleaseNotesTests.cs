namespace NotifyVice.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;

    // What's new and the notes of a release: the changelog split into versions, and the markdown as it is drawn.
    public static class ReleaseNotesTests
    {
        const string Sample = "# Changelog\n\n## NotifyVice 3.0.0\n\n20 December 2026.\n\n| | |\n|---|---|\n| Product code | `{X}` |\n| Files | `a` |\n\n### New\n\n- **Themes**: six, see [the guide](https://example.com/guide)\n  - nested `code`\n\n## NotifyVice 2.0.0\n\n1 December 2026.\n\n- older\n\n## NotifyVice 1.0.0\n\n1 November 2026. First version.\n\n- first\n";

        static string Disk()
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            for (int i = 0; i < 5 && dir != null; i++)
            {
                string p = Path.Combine(dir, "CHANGELOG.md");
                if (File.Exists(p)) return File.ReadAllText(p);
                dir = Path.GetDirectoryName(dir);
            }
            return File.Exists("CHANGELOG.md") ? File.ReadAllText("CHANGELOG.md") : "";
        }

        public static void Run()
        {
            string saved = ReleaseNotes.Changelog;
            try
            {
                Versions();
                FromDisk();
                Blocks();
                Words();
                Release();
            }
            finally { ReleaseNotes.Changelog = saved; }
        }

        static void Versions()
        {
            List<ReleaseNotes.NoteVersion> list = ReleaseNotes.Versions(Sample, "2.0.0");
            string order = "";
            foreach (ReleaseNotes.NoteVersion v in list) order += v.Version + " ";
            T.Equal("3.0.0 2.0.0 1.0.0 ", order, "the versions of a changelog in the order given");
            T.Check(list[0].Title == "NotifyVice 3.0.0" && list[0].Date == "20 December 2026" && list[1].Current && !list[0].Current, "each version has its title and date, and the one in use is marked");
            T.Check(list[2].Date == "1 November 2026", "a date followed by words is still the date");
            T.Check(!list[0].Body.Contains("Product code") && !list[0].Body.Contains("20 December") && list[0].Body.Contains("### New"), "a version shows without its date and the product code table");
            T.Equal("## NotifyVice 2.0.0\n\n1 December 2026.\n\n- older", ReleaseNotes.Section(Sample, "2.0.0"), "one section of the changelog");
            string span = ReleaseNotes.Sections(Sample, "1.0.0", "2.0.0");
            T.Check(span.Contains("NotifyVice 2.0.0") && !span.Contains("3.0.0") && !span.Contains("1.0.0"), "the sections after one version and up to another");
            T.Check(ReleaseNotes.Sections(Sample, null, "2.0.0").Contains("1.0.0") && ReleaseNotes.Section(Sample, "9.9.9") == "", "no start means from the first, and a missing version is empty");
            string date;
            string body = ReleaseNotes.Tidy("## NotifyVice 3.0.0\n\n20 December 2026.\n\n| | |\n|---|---|\n| Product code | `{X}` |\n\nIntro.\n\n| Key | Meaning |\n|---|---|\n| F6 | Findings |\n\n- one", out date);
            T.Check(date == "20 December 2026" && body.StartsWith("Intro.", StringComparison.Ordinal) && body.Contains("| F6 | Findings |") && !body.Contains("Product code"), "Tidy drops the title, the date and the deployment table, and keeps other tables");
            T.Check(ReleaseNotes.Tidy(null, out date) == "" && date == null, "no notes tidy to nothing");
            T.Check(ReleaseNotes.Versions(null, "1.0.0").Count == 0, "no changelog has no versions");
        }

        static void FromDisk()
        {
            string log = Disk();
            T.Check(log.Length > 0, "CHANGELOG.md is found");
            ReleaseNotes.Changelog = log;
            T.Check(ReleaseNotes.Changelog == log, "the changelog can be set");
            string s = ReleaseNotes.Section(log, "0.0.2");
            T.Check(s.StartsWith("## NotifyVice 0.0.2", StringComparison.Ordinal) && s.Contains("Test on this PC") && !s.Contains("Windows notification"), "the section of 0.0.2 is the one in CHANGELOG.md");
            List<ReleaseNotes.NoteVersion> list = ReleaseNotes.Versions(log, "0.0.2");
            T.Check(list.Count >= 2 && list[list.Count - 1].Version == "0.0.1", "the changelog on disk splits into versions down to 0.0.1");
            ReleaseNotes.Changelog = "";
            T.Check(ReleaseNotes.Changelog == "" && ReleaseNotes.Versions(ReleaseNotes.Changelog, "1.0.0").Count == 0, "an empty changelog reads as no versions");
            T.Check(ReleaseNotes.ChangelogUrl == "https://github.com/Baldissera88/NotifyVice/blob/main/CHANGELOG.md", "the changelog on GitHub");
        }

        static void Blocks()
        {
            List<NoteBlock> p = ReleaseNotes.Parse("Use **bold** and `code` and [the **site**](https://x.y) here.");
            T.Check(p.Count == 1 && p[0].Kind == NoteKind.Paragraph, "a line is a paragraph");
            bool bold = false, code = false, link = false, raw = false;
            foreach (NoteRun r in p[0].Runs)
            {
                if (r.Bold && r.Text == "bold") bold = true;
                if (r.Code && r.Text == "code") code = true;
                if (r.Url == "https://x.y" && r.Bold) link = true;
                if (r.Text.Contains("**") || r.Text.Contains("](") || r.Text.Contains("`")) raw = true;
            }
            T.Check(bold && code && link && !raw, "bold, code and links are runs, and no marks are left in the text");

            List<NoteBlock> q = ReleaseNotes.Parse("## Title\n\n| | |\n|---|---|\n| Key | Meaning |\n\n- one\n  - two\n\n```\nraw **text**\n```\nline one\nline two");
            int heads = 0, bullets = 0, rows = 0, codes = 0, deep = 0;
            foreach (NoteBlock b in q)
            {
                if (b.Kind == NoteKind.Heading) heads++;
                if (b.Kind == NoteKind.Bullet) { bullets++; if (b.Depth > 0) deep++; }
                if (b.Kind == NoteKind.Row) rows++;
                if (b.Kind == NoteKind.Code) { codes++; T.Check(b.Lines.Count == 1 && b.Lines[0] == "raw **text**", "a code block keeps its text as it is"); }
            }
            T.Check(heads == 1 && bullets == 2 && deep == 1 && rows == 1 && codes == 1, "headings, bullets, a nested bullet, a table row and a code block");
            T.Check(q[q.Count - 1].Kind == NoteKind.Paragraph && q[q.Count - 1].Runs[0].Text == "line one line two", "lines after a code block join into one paragraph");

            List<NoteBlock> list = ReleaseNotes.Parse(Sample);
            int sub = 0;
            foreach (NoteBlock b in list) if (b.Kind == NoteKind.Subheading) sub++;
            T.Check(sub == 1, "### is a sub heading");
        }

        static void Words()
        {
            Func<string, int> measure = delegate (string s) { return s.Length * 10; };
            List<string> parts = ReleaseNotes.BreakWord("C:\\Users\\Contoso\\AppData\\Local\\NotifyVice\\Updates", 100, measure);
            bool fits = true;
            string joined = "";
            foreach (string part in parts) { if (part.Length > 10) fits = false; joined += part; }
            T.Check(parts.Count > 1 && fits && joined == "C:\\Users\\Contoso\\AppData\\Local\\NotifyVice\\Updates", "a word wider than the line is broken into parts that fit and lose nothing");
            List<string> narrow = ReleaseNotes.BreakWord("abc", 3, measure);
            T.Check(narrow.Count == 3 && narrow[0] == "a", "at least one character goes on each line");
            T.Check(ReleaseNotes.BreakWord("", 100, measure).Count == 0, "no word, no parts");
        }

        static void Release()
        {
            string body = "Fixed a thing.\n\n- one\n\n### Deployment\n\n| Product code | x |\n";
            T.Equal("Fixed a thing.\n\n- one", ReleaseNotes.FromRelease(body), "the notes of a release stop at the deployment part");
            T.Check(ReleaseNotes.FromRelease("### Deployment\nx") == null && ReleaseNotes.FromRelease(null) == null, "no notes give null");
            string verified = "### Verify this download\n\nsteps\n\n### What's new\n\nFixed a thing.\n\n- one\n\n### SHA256\n\nabc";
            T.Equal("Fixed a thing.\n\n- one", ReleaseNotes.FromRelease(verified), "the verify part before What's new is left out");
            T.Check(ReleaseNotes.FromRelease("### Verify this download\n\nx\n\n### Deployment\nx") == null, "a release with only the verify part has no notes");
        }
    }
}
