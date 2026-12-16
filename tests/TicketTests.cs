namespace NotifyVice.Tests
{
    using System;
    using System.Collections.Generic;

    public static class TicketTests
    {
        static Sent Make(int devices)
        {
            Sent s = new Sent();
            s.ScriptId = "abc-123";
            s.DisplayName = "NotifyVice | Planned restart | 2026-12-15 10:00";
            s.CreatedUtc = new DateTime(2026, 12, 15, 9, 0, 0, DateTimeKind.Utc);
            s.By = "admin@contoso.com";
            s.TargetText = "All Windows devices";
            s.Delivery = "Now";
            s.Message = new Message();
            s.Message.Title = "Planned restart";
            s.Message.Severity = Severity.Warning;
            s.Message.Display = Display.Window;
            for (int i = 0; i < devices; i++)
            {
                Receipt r = new Receipt();
                r.DeviceName = "CONTOSO-PC" + i;
                r.User = "user" + i + "@contoso.com";
                r.Result = i % 2 == 0 ? ResultKind.Acknowledged : ResultKind.Waiting;
                r.TimeUtc = i % 2 == 0 ? (DateTime?)new DateTime(2026, 12, 15, 9, 5, 0, DateTimeKind.Utc) : null;
                r.Output = "line one\r\nline two";
                s.Receipts.Add(r);
            }
            s.ReceiptsRead = true;
            return s;
        }

        public static void Run()
        {
            Sent s = Make(3);
            string t = TicketText.For(s, null, "Contoso", "3.0.0");
            T.Check(t.StartsWith("NotifyVice 3.0.0"), "ticket starts with the version");
            T.Check(t.Contains("Tenant: Contoso"), "ticket names the tenant");
            T.Check(t.Contains("Message: Planned restart"), "ticket has the title");
            T.Check(t.Contains("Severity: Warning"), "ticket has the severity");
            T.Check(t.Contains("Shown as: Window to confirm"), "ticket has the display");
            T.Check(t.Contains("Sent: " + s.CreatedUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm")), "ticket has the local sent time");
            T.Check(t.Contains("Sent by: admin@contoso.com"), "ticket has who sent it");
            T.Check(t.Contains("To: All Windows devices"), "ticket has the target");
            T.Check(t.Contains("Delivery: Now"), "ticket has the delivery");
            T.Check(t.Contains("Results: 2 reached"), "ticket has the summary");
            T.Check(t.Contains("3 devices"), "ticket counts the devices");
            T.Check(t.Contains("CONTOSO-PC0 | user0@contoso.com | Read | "), "ticket row for a device");
            T.Check(t.Contains("CONTOSO-PC1 | user1@contoso.com | Waiting | "), "ticket row for a waiting device");
            T.Check(t.Contains("line one line two"), "output is on one line");
            T.Check(t.TrimEnd().EndsWith("Failed = the script failed."), "ticket ends with the legend");

            List<Receipt> some = new List<Receipt>();
            some.Add(s.Receipts[1]);
            string one = TicketText.For(s, some, "Contoso", "3.0.0");
            T.Check(one.Contains("1 device\r\n") && one.Contains("CONTOSO-PC1") && !one.Contains("CONTOSO-PC0"), "only the given rows are printed");

            Sent big = Make(205);
            string cut = TicketText.For(big, null, "Contoso", "3.0.0");
            T.Check(cut.Contains("CONTOSO-PC199 |") && !cut.Contains("CONTOSO-PC200 |"), "ticket stops at 200 rows");
            T.Check(cut.Contains("5 more devices not copied"), "ticket says how many were not copied");
            string small = TicketText.For(big, null, "Contoso", "3.0.0", 3);
            T.Check(small.Contains("202 more devices not copied"), "the limit can be set");

            Sent unread = Make(2);
            unread.ReceiptsRead = false;
            unread.Receipts.Clear();
            string u = TicketText.For(unread, null, "", "");
            T.Check(u.Contains("Results: not read yet") && !u.Contains("Tenant:"), "unread results and no tenant are said plainly");
            T.Check(TicketText.For(null, null, "x", "y") == "", "no message: empty text");
            Sent plain = new Sent();
            plain.DisplayName = "Some remediation";
            T.Check(TicketText.For(plain, null, "Contoso", "3.0.0").Contains("Message: Some remediation"), "a sent item without message data still copies");
        }
    }
}
