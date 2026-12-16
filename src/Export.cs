namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Text;

    // Exports of what the devices reported, and of the list of sent messages: CSV for Excel, or one HTML file.
    public static class Exporter
    {
        public const int MaxRows = 100000;
        public static readonly string[] ResultHeader = { "Device", "User", "Result", "Time", "Output" };
        public static readonly string[] ListHeader = { "Sent", "Title", "Severity", "Shown as", "To", "Delivery", "Shown until", "By", "Devices", "Reached", "Read", "Waiting", "Failed", "Remediation ID" };

        // One CSV field, quoted the RFC 4180 way. A cell that starts with = + - @ tab or CR gets a leading apostrophe,
        // so Excel does not read it as a formula.
        public static string CsvCell(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            char first = s[0];
            if (first == '=' || first == '+' || first == '-' || first == '@' || first == '\t' || first == '\r') s = "'" + s;
            if (s.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) < 0) return s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        // ISO 8601 in UTC, so the time means the same on every PC.
        public static string IsoTime(DateTime? utc)
        {
            return utc.HasValue ? utc.Value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) : "";
        }

        static void Record(StringBuilder b, string[] cells)
        {
            for (int i = 0; i < cells.Length; i++)
            {
                if (i > 0) b.Append(',');
                b.Append(CsvCell(cells[i]));
            }
            b.Append("\r\n");
        }

        static int Cap(int count)
        {
            return Math.Min(count, MaxRows);
        }

        // The devices of one message. The caller writes the byte order mark (see Save).
        public static string Csv(Sent s, IList<Receipt> rows)
        {
            if (rows == null) rows = s != null ? s.Receipts : new List<Receipt>();
            StringBuilder b = new StringBuilder();
            Record(b, ResultHeader);
            int n = Cap(rows.Count);
            for (int i = 0; i < n; i++)
            {
                Receipt r = rows[i];
                Record(b, new string[] { r.DeviceName, r.User, r.ResultText, IsoTime(r.TimeUtc), r.Output });
            }
            return b.ToString();
        }

        // The list of sent messages.
        public static string SentListCsv(IList<Sent> list)
        {
            StringBuilder b = new StringBuilder();
            Record(b, ListHeader);
            if (list == null) return b.ToString();
            int n = Cap(list.Count);
            for (int i = 0; i < n; i++)
            {
                Sent s = list[i];
                Message m = s.Message;
                string read = s.ReceiptsRead ? s.Receipts.Count.ToString(CultureInfo.InvariantCulture) : "";
                Record(b, new string[]
                {
                    IsoTime(s.CreatedUtc),
                    s.Title,
                    m != null ? m.Severity.ToString() : "",
                    m == null ? "" : m.Display == Display.Window ? "Window" : "Notification",
                    s.TargetText,
                    s.Delivery,
                    m != null ? IsoTime(m.ExpiresUtc) : "",
                    s.By,
                    s.Targeted > 0 ? s.Targeted.ToString(CultureInfo.InvariantCulture) : read,
                    s.ReceiptsRead ? s.ReachedCount.ToString(CultureInfo.InvariantCulture) : "",
                    s.ReceiptsRead ? s.Count(ResultKind.Acknowledged).ToString(CultureInfo.InvariantCulture) : "",
                    s.ReceiptsRead ? s.Count(ResultKind.Waiting).ToString(CultureInfo.InvariantCulture) : "",
                    s.ReceiptsRead ? s.Count(ResultKind.Failed).ToString(CultureInfo.InvariantCulture) : "",
                    s.ScriptId
                });
            }
            return b.ToString();
        }

        public static string Escape(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder b = new StringBuilder(s.Length + 16);
            foreach (char c in s)
            {
                switch (c)
                {
                    case '&': b.Append("&amp;"); break;
                    case '<': b.Append("&lt;"); break;
                    case '>': b.Append("&gt;"); break;
                    case '"': b.Append("&quot;"); break;
                    case '\'': b.Append("&#39;"); break;
                    default:
                        if (c < ' ' && c != '\n' && c != '\r' && c != '\t') b.Append(' ');
                        else b.Append(c);
                        break;
                }
            }
            return b.ToString();
        }

        const string Style =
            "body{font-family:\"Segoe UI\",Arial,sans-serif;font-size:14px;color:#1b1b1b;background:#fff;margin:24px;}" +
            "h1{font-size:22px;font-weight:600;margin:0 0 12px 0;}" +
            "dl{margin:0 0 20px 0;display:grid;grid-template-columns:max-content 1fr;gap:4px 16px;}" +
            "dt{color:#5d5d5d;}dd{margin:0;}" +
            "table{border-collapse:collapse;width:100%;font-size:12.5px;}" +
            "th{text-align:left;background:#f3f3f3;border-bottom:2px solid #c8c8c8;padding:5px 8px;}" +
            "td{border-bottom:1px solid #e3e3e3;padding:4px 8px;vertical-align:top;}" +
            "td.o{font-family:Consolas,\"Courier New\",monospace;white-space:pre-wrap;word-break:break-word;}" +
            "td.t{white-space:nowrap;}" +
            "td:first-child{border-left:4px solid #b4b4b4;}" +
            "tr.ok td:first-child{border-left-color:#1e7a34;}" +
            "tr.w td:first-child{border-left-color:#d08a00;}tr.w{background:#fff8e8;}" +
            "tr.e td:first-child{border-left-color:#c42b1c;}tr.e{background:#fdf1f0;}" +
            ".note{color:#5d5d5d;margin:10px 0;}" +
            "@media print{body{margin:10mm;}table{font-size:9pt;}thead{display:table-header-group;}tr{page-break-inside:avoid;}}";

        public static string RowClass(ResultKind k)
        {
            switch (k)
            {
                case ResultKind.Shown:
                case ResultKind.Acknowledged: return "ok";
                case ResultKind.Waiting:
                case ResultKind.NotAcknowledged:
                case ResultKind.NoUser: return "w";
                case ResultKind.Failed: return "e";
                default: return "i";
            }
        }

        // One HTML file: inline style, no scripts. The edge of each row is coloured by result.
        public static string Html(Sent s, IList<Receipt> rows, string tenantLabel, string version)
        {
            return Html(s, rows, tenantLabel, version, DateTime.Now);
        }

        public static string Html(Sent s, IList<Receipt> rows, string tenantLabel, string version, DateTime exported)
        {
            if (rows == null) rows = s != null ? s.Receipts : new List<Receipt>();
            Message m = s != null ? s.Message : null;
            string title = s != null ? s.Title : "";
            StringBuilder w = new StringBuilder();
            w.Append("<!DOCTYPE html>\r\n<html lang=\"en\">\r\n<head>\r\n<meta charset=\"utf-8\">\r\n");
            w.Append("<title>NotifyVice results: ").Append(Escape(title)).Append("</title>\r\n<style>").Append(Style).Append("</style>\r\n</head>\r\n<body>\r\n");
            w.Append("<h1>").Append(Escape(title)).Append("</h1>\r\n<dl>\r\n");
            Item(w, "Tenant", tenantLabel);
            if (m != null)
            {
                Item(w, "Severity", m.Severity.ToString());
                Item(w, "Shown as", m.Display == Display.Window ? "Window to confirm" : "Notification");
            }
            if (s != null)
            {
                Item(w, "Sent", TicketText.When(s.CreatedUtc));
                Item(w, "Sent by", s.By);
                Item(w, "To", s.TargetText);
                Item(w, "Delivery", s.Delivery);
                if (s.Deleted) Item(w, "Status", "Deleted from Intune" + (s.DeletedUtc.HasValue ? " " + TicketText.When(s.DeletedUtc) : "") + ". The results are the last ones read before it was deleted");
                Item(w, "Results", s.ReceiptsRead ? s.Summary : "not read yet");
            }
            Item(w, "Exported", exported.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            Item(w, "NotifyVice", version);
            w.Append("</dl>\r\n");
            if (rows.Count > MaxRows)
                w.Append("<p class=\"note\">There are ").Append(rows.Count.ToString("N0", CultureInfo.InvariantCulture)).Append(" devices. Only the first ")
                    .Append(MaxRows.ToString("N0", CultureInfo.InvariantCulture)).Append(" are in this file.</p>\r\n");
            w.Append("<table>\r\n<thead><tr>");
            foreach (string h in ResultHeader) w.Append("<th>").Append(h).Append("</th>");
            w.Append("</tr></thead>\r\n<tbody>\r\n");
            int n = Cap(rows.Count);
            for (int i = 0; i < n; i++)
            {
                Receipt r = rows[i];
                w.Append("<tr class=\"").Append(RowClass(r.Result)).Append("\">");
                w.Append("<td>").Append(Escape(r.DeviceName)).Append("</td>");
                w.Append("<td>").Append(Escape(r.User)).Append("</td>");
                w.Append("<td>").Append(Escape(r.ResultText)).Append("</td>");
                w.Append("<td class=\"t\">").Append(Escape(IsoTime(r.TimeUtc).Replace('T', ' ').Replace("Z", " UTC"))).Append("</td>");
                w.Append("<td class=\"o\">").Append(Escape((r.Output ?? "").Trim())).Append("</td></tr>\r\n");
            }
            w.Append("</tbody>\r\n</table>\r\n</body>\r\n</html>\r\n");
            return w.ToString();
        }

        static void Item(StringBuilder w, string name, string value)
        {
            if (string.IsNullOrEmpty(value)) return;
            w.Append("<dt>").Append(name).Append("</dt><dd>").Append(Escape(value)).Append("</dd>\r\n");
        }

        // A file name for an export: NotifyVice-<title>-<yyyyMMdd>.<ext>, with nothing in the title that a file name cannot hold.
        public static string FileName(string title, DateTime now, string ext)
        {
            StringBuilder b = new StringBuilder();
            char[] bad = "\\/:*?\"<>|".ToCharArray();
            foreach (char c in title ?? "")
            {
                if (Array.IndexOf(bad, c) >= 0 || c < ' ') continue;
                b.Append(char.IsWhiteSpace(c) ? '-' : c);
            }
            string t = b.ToString().Trim('-', '.');
            if (t.Length > 40) t = t.Substring(0, 40).Trim('-', '.');
            return "NotifyVice-" + (t.Length > 0 ? t + "-" : "") + now.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + "." + ext;
        }

        // Writes the file: CSV as UTF-8 with a byte order mark, so Excel reads the characters right; HTML as UTF-8 without one.
        public static void Save(string path, string text, bool html)
        {
            using (StreamWriter w = new StreamWriter(path, false, new UTF8Encoding(!html)))
            {
                w.Write(text);
            }
        }
    }
}
