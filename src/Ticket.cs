namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Text;

    // What "Copy for ticket" puts on the clipboard: plain text that reads well in a ticket or an e-mail. It names the tenant and the
    // devices on purpose, as it is the admin's own clipboard.
    public static class TicketText
    {
        public const int MaxRows = 200;

        public static string For(Sent s, IList<Receipt> rows, string tenantLabel, string version)
        {
            return For(s, rows, tenantLabel, version, MaxRows);
        }

        public static string For(Sent s, IList<Receipt> rows, string tenantLabel, string version, int max)
        {
            if (s == null) return "";
            if (max < 1) max = MaxRows;
            if (rows == null) rows = s.Receipts;
            StringBuilder b = new StringBuilder();
            Message m = s.Message;
            b.Append("NotifyVice").Append(string.IsNullOrEmpty(version) ? "" : " " + version).Append("\r\n");
            if (!string.IsNullOrEmpty(tenantLabel)) Line(b, "Tenant", tenantLabel);
            Line(b, "Message", s.Title);
            if (m != null)
            {
                Line(b, "Severity", m.Severity.ToString());
                Line(b, "Shown as", m.Display == Display.Window ? "Window to confirm" : "Notification");
            }
            Line(b, "Sent", When(s.CreatedUtc));
            Line(b, "Sent by", s.By);
            Line(b, "To", s.TargetText);
            Line(b, "Delivery", s.Delivery);
            if (m != null) Line(b, "Shown until", When(m.ExpiresUtc));
            if (s.Withdrawn) Line(b, "Status", "Withdrawn");
            if (s.Deleted) Line(b, "Status", "Deleted from Intune" + (s.DeletedUtc.HasValue ? " " + When(s.DeletedUtc) : "") + ". The results are the last ones read before it was deleted");
            Line(b, "Results", s.ReceiptsRead ? s.Summary : "not read yet");
            b.Append("\r\n");

            if (rows.Count == 0)
            {
                b.Append(s.ReceiptsRead ? "No device has reported yet.\r\n" : "No devices listed. Read the results first.\r\n");
            }
            else
            {
                b.Append(rows.Count == 1 ? "1 device" : rows.Count.ToString(CultureInfo.InvariantCulture) + " devices").Append("\r\n");
                b.Append("Device | User | Result | Time | Output\r\n");
                int n = 0;
                foreach (Receipt r in rows)
                {
                    if (n >= max) break;
                    n++;
                    b.Append(Cell(r.DeviceName)).Append(" | ").Append(Cell(r.User)).Append(" | ").Append(r.ResultText).Append(" | ")
                        .Append(When(r.TimeUtc)).Append(" | ").Append(Txt.Short(Cell(r.Output), 120)).Append("\r\n");
                }
                if (rows.Count > n)
                    b.Append((rows.Count - n).ToString(CultureInfo.InvariantCulture)).Append(rows.Count - n == 1 ? " more device not copied" : " more devices not copied").Append("\r\n");
            }
            b.Append("\r\n").Append(Legend).Append("\r\n");
            return b.ToString();
        }

        public const string Legend = "Results: Read = the user pressed the button. Shown = the message was shown. Not confirmed = the window closed without a press. "
            + "Waiting = the device has not reported yet. Nobody signed in = no user to show it to. Expired = it was past its end time. Failed = the script failed.";

        static void Line(StringBuilder b, string name, string value)
        {
            if (string.IsNullOrEmpty(value)) return;
            b.Append(name).Append(": ").Append(Cell(value)).Append("\r\n");
        }

        static string Cell(string s)
        {
            return string.IsNullOrEmpty(s) ? "" : System.Text.RegularExpressions.Regex.Replace(s, @"\s+", " ").Trim();
        }

        // Local time, as the admin sees it in the lists.
        public static string When(DateTime? utc)
        {
            return utc.HasValue ? utc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : "";
        }

        public static string When(DateTime utc)
        {
            return utc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        }
    }
}
