namespace NotifyVice.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;

    public static class ExportTests
    {
        static Sent Make()
        {
            Sent s = new Sent();
            s.ScriptId = "abc-123";
            s.CreatedUtc = new DateTime(2026, 12, 15, 9, 0, 0, DateTimeKind.Utc);
            s.By = "admin@contoso.com";
            s.TargetText = "All Windows devices";
            s.Delivery = "Now";
            s.Message = new Message();
            s.Message.Title = "Restart <tonight> & \"more\"";
            s.ReceiptsRead = true;
            Receipt a = new Receipt();
            a.DeviceName = "=CMD()";
            a.User = "ann, \"A\" <ann@contoso.com>";
            a.Result = ResultKind.Acknowledged;
            a.TimeUtc = new DateTime(2026, 12, 15, 9, 5, 7, DateTimeKind.Utc);
            a.Output = "ok\r\nsecond line";
            Receipt b = new Receipt();
            b.DeviceName = "CONTOSO-PC2";
            b.User = "@bob";
            b.Result = ResultKind.Failed;
            b.Output = "<script>alert(1)</script>";
            Receipt c = new Receipt();
            c.DeviceName = "CONTOSO-PC3";
            c.User = "-1+1";
            s.Receipts.Add(a);
            s.Receipts.Add(b);
            s.Receipts.Add(c);
            return s;
        }

        public static void Run()
        {
            T.Equal("'=CMD()", Exporter.CsvCell("=CMD()"), "= gets an apostrophe");
            T.Equal("'+1", Exporter.CsvCell("+1"), "+ gets an apostrophe");
            T.Equal("'-1", Exporter.CsvCell("-1"), "- gets an apostrophe");
            T.Equal("'@x", Exporter.CsvCell("@x"), "@ gets an apostrophe");
            T.Equal("'\tx", Exporter.CsvCell("\tx"), "tab gets an apostrophe");
            T.Equal("plain", Exporter.CsvCell("plain"), "plain text is kept");
            T.Equal("\"a,b\"", Exporter.CsvCell("a,b"), "comma is quoted");
            T.Equal("\"say \"\"hi\"\"\"", Exporter.CsvCell("say \"hi\""), "quotes are doubled");
            T.Equal("", Exporter.CsvCell(null), "null is empty");
            T.Equal("2026-12-15T09:05:07Z", Exporter.IsoTime(new DateTime(2026, 12, 15, 9, 5, 7, DateTimeKind.Utc)), "ISO time in UTC");
            T.Equal("", Exporter.IsoTime(null), "no time: empty");

            Sent s = Make();
            string csv = Exporter.Csv(s, null);
            string[] lines = csv.Split(new string[] { "\r\n" }, StringSplitOptions.None);
            T.Equal("Device,User,Result,Time,Output", lines[0], "CSV header");
            T.Check(csv.Contains("'=CMD(),\"ann, \"\"A\"\" <ann@contoso.com>\",Read,2026-12-15T09:05:07Z,\"ok\r\nsecond line\""), "CSV record with guard and quoting");
            T.Check(csv.Contains("CONTOSO-PC2,'@bob,Failed,,<script>alert(1)</script>"), "CSV keeps text and guards @");
            T.Check(csv.Contains("CONTOSO-PC3,'-1+1,Waiting,,"), "CSV guards a leading minus");
            T.Check(csv.EndsWith("\r\n"), "CSV records end with CR LF");

            string path = Path.Combine(Path.GetTempPath(), "notifyvice-export-test-" + Guid.NewGuid().ToString("N") + ".csv");
            try
            {
                Exporter.Save(path, csv, false);
                byte[] raw = File.ReadAllBytes(path);
                T.Check(raw.Length > 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF, "CSV file starts with a UTF-8 byte order mark");
                Exporter.Save(path, "<html></html>", true);
                raw = File.ReadAllBytes(path);
                T.Check(raw.Length > 0 && raw[0] == (byte)'<', "HTML file has no byte order mark");
            }
            finally { if (File.Exists(path)) File.Delete(path); }

            string html = Exporter.Html(s, null, "Contoso", "3.0.0", new DateTime(2026, 12, 15, 12, 0, 0));
            T.Check(html.IndexOf("<script", StringComparison.OrdinalIgnoreCase) < 0, "HTML has no script tag");
            T.Check(html.Contains("&lt;script&gt;alert(1)&lt;/script&gt;"), "HTML encodes the output");
            T.Check(html.Contains("Restart &lt;tonight&gt; &amp; &quot;more&quot;"), "HTML encodes the title");
            T.Check(html.Contains("<tr class=\"ok\">") && html.Contains("<tr class=\"e\">") && html.Contains("<tr class=\"w\">"), "HTML colours rows by result");
            T.Check(html.Contains("Exported</dt><dd>2026-12-15 12:00") && html.Contains("<dd>3.0.0</dd>"), "HTML header has the time and version");
            T.Check(html.Contains("<style>") && html.IndexOf("http", StringComparison.OrdinalIgnoreCase) < 0, "HTML is one file with inline style");

            List<Sent> list = new List<Sent>();
            list.Add(s);
            Sent other = new Sent();
            other.ScriptId = "zzz";
            other.DisplayName = "=HYPERLINK(\"x\")";
            list.Add(other);
            string lcsv = Exporter.SentListCsv(list);
            string[] ll = lcsv.Split(new string[] { "\r\n" }, StringSplitOptions.None);
            T.Equal(string.Join(",", Exporter.ListHeader), ll[0], "list CSV header");
            T.Check(ll[1].StartsWith("2026-12-15T09:00:00Z,"), "list CSV starts with the ISO sent time");
            T.Check(ll[1].EndsWith(",abc-123"), "list CSV ends with the remediation ID");
            T.Check(ll[2].Contains("'=HYPERLINK"), "list CSV guards a title that starts with =");

            Sent huge = new Sent();
            for (int i = 0; i < Exporter.MaxRows + 5; i++)
            {
                Receipt r = new Receipt();
                r.DeviceName = "D" + i;
                huge.Receipts.Add(r);
            }
            string hc = Exporter.Csv(huge, null);
            int rows = hc.Split(new string[] { "\r\n" }, StringSplitOptions.None).Length - 2;
            T.Equal(Exporter.MaxRows, rows, "CSV stops at 100,000 rows");
            T.Check(Exporter.Html(huge, null, "", "").Contains("Only the first 100,000"), "HTML says when it was cut");

            DateTime day = new DateTime(2026, 12, 15);
            T.Equal("NotifyVice-Planned-restart-20261215.csv", Exporter.FileName("Planned restart", day, "csv"), "file name from the title");
            T.Equal("NotifyVice-ab-20261215.html", Exporter.FileName("a/b:", day, "html"), "file name drops characters that cannot be used");
            T.Equal("NotifyVice-20261215.csv", Exporter.FileName("", day, "csv"), "file name without a title");
            T.Check(Exporter.FileName(new string('x', 100), day, "csv").Length < 70, "file name is short");
        }
    }
}
