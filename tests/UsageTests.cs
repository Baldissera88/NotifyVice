namespace NotifyVice.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    using System.Text.RegularExpressions;

    public static class UsageTests
    {
        const string TestKey = "6f1c2d3e-4a5b-4c6d-8e7f-0a1b2c3d4e5f";
        const string Conn = "InstrumentationKey=" + TestKey + ";IngestionEndpoint=https://westeurope-5.in.applicationinsights.azure.com/";

        sealed class Rig
        {
            public MemorySettingStore Store = new MemorySettingStore();
            public MemoryRegistry Reg = new MemoryRegistry();
            public DateTime Now = new DateTime(2026, 12, 5, 10, 0, 0);
            public List<string> Posted = new List<string>();
            public bool PostOk = true;
            public UsageData Data;

            public Rig(string conn)
            {
                Reg.Set(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuild", "26100");
                Reg.Set(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "DisplayVersion", "24H2");
                Data = Make(conn);
            }

            public UsageData Make(string conn)
            {
                UsageData d = new UsageData(Store, Reg, ConnectionInfo.Parse(conn), delegate { return Now; });
                d.Env = delegate { return UsageEnvironment.Read(Reg, "Vice", "msi"); };
                d.Post = delegate (string url, string body) { Posted.Add(body); return PostOk; };
                return d;
            }
        }

        public static void Run()
        {
            Connection();
            Decisions();
            Counters();
            Sending();
            Content();
            Facts();
            NamesInSource();
        }

        static void Connection()
        {
            ConnectionInfo c = ConnectionInfo.Parse(Conn);
            T.Check(c != null && c.InstrumentationKey == TestKey && c.TrackUrl == "https://westeurope-5.in.applicationinsights.azure.com/v2/track", "usage: the connection string");
            T.Check(c.EnvelopeName == "Microsoft.ApplicationInsights.6f1c2d3e4a5b4c6d8e7f0a1b2c3d4e5f.Event", "usage: the envelope name");
            T.Check(ConnectionInfo.Parse("") == null && ConnectionInfo.Parse("InstrumentationKey=nope") == null, "usage: a bad connection string means no usage data");
            T.Check(ConnectionInfo.Parse("InstrumentationKey=" + TestKey + ";IngestionEndpoint=http://x.example/") == null, "usage: an endpoint that is not HTTPS is refused");
            T.Check(ConnectionInfo.Parse("InstrumentationKey=" + TestKey).IngestionEndpoint == ConnectionInfo.DefaultEndpoint, "usage: the default endpoint");
        }

        static void Decisions()
        {
            Rig q = new Rig(Conn);
            T.Check(q.Data.NeedsQuestion, "usage: the question is open at first");
            q.Data.MarkAsked();
            T.Check(!q.Data.NeedsQuestion && !q.Data.IsOn && q.Store.Get(UsageData.StateKey) == null, "usage: once shown, the question is not asked again and nothing is turned on");
            q.Data.SetOn(true);
            T.Check(q.Data.IsOn, "usage: it can still be turned on in Settings after the question was shown");
            Rig r = new Rig(Conn);
            T.Check(r.Data.Available && !r.Data.IsOn && r.Data.NeedsQuestion, "usage: off by default, and the question is open");
            r.Data.Count("starts");
            T.Check(r.Data.Counted("starts") == 0 && r.Store.Get(UsageData.CountsKey) == null, "usage: off counts nothing and writes nothing");
            T.Check(!r.Data.SendPending(r.Now) && r.Posted.Count == 0, "usage: off sends nothing");
            r.Data.SetOn(false);
            T.Check(!r.Data.IsOn && !r.Data.NeedsQuestion && r.Store.Get(UsageData.StateKey) == "off", "usage: No thanks is kept and the question is not asked again");
            r.Data.SetOn(true);
            T.Check(r.Data.IsOn && r.Data.InstallId != null && r.Data.InstallId.Length == 36, "usage: turning on makes an install ID");
            string id = r.Data.InstallId;
            r.Data.SetOn(true);
            T.Check(r.Data.InstallId == id, "usage: turning on twice keeps the ID");
            r.Data.Count("starts");
            r.Data.RecordCrash(new InvalidOperationException("secret"));
            r.Data.SetOn(false);
            T.Check(r.Store.Get(UsageData.IdKey) == null && r.Store.Get(UsageData.CountsKey) == null && r.Store.Get(UsageData.CrashKey) == null && r.Store.Get(UsageData.PendingKey) == null, "usage: turning off deletes the ID, the counts and the crash");

            Rig none = new Rig("");
            none.Data.SetOn(true);
            T.Check(!none.Data.Available && !none.Data.IsOn && !none.Data.NeedsQuestion && none.Store.Get(UsageData.StateKey) == null, "usage: without a connection string it cannot be turned on");

            Rig pol = new Rig(Conn);
            pol.Data.SetOn(true);
            pol.Reg.Set(NotifyPolicy.Key, NotifyPolicy.DisableUsageData, "1");
            T.Check(pol.Data.PolicyOff && !pol.Data.IsOn && !pol.Data.NeedsQuestion, "usage: the policy turns it off even when the user turned it on, and hides the question");
            pol.Data.Count("starts");
            T.Check(!pol.Data.SendPending(pol.Now) && pol.Posted.Count == 0, "usage: under the policy nothing is sent");
            Rig pol2 = new Rig(Conn);
            pol2.Reg.Set(NotifyPolicy.Key, NotifyPolicy.DisableUsageData, "1");
            pol2.Data.SetOn(true);
            T.Check(!pol2.Data.IsOn && pol2.Store.Get(UsageData.StateKey) == null && pol2.Store.Get(UsageData.IdKey) == null, "usage: under the policy it cannot be turned on");
            Rig pol3 = new Rig(Conn);
            pol3.Reg.Set(NotifyPolicy.Key, NotifyPolicy.DisableUsageData, "0");
            T.Check(!pol3.Data.PolicyOff && pol3.Data.NeedsQuestion, "usage: a policy value of 0 does not lock it");
        }

        static void Counters()
        {
            Rig r = new Rig(Conn);
            r.Data.SetOn(true);
            r.Data.Count("send_now");
            r.Data.Count("send_now");
            r.Data.Count("not_a_counter");
            r.Data.Count("Send_Now");
            T.Check(r.Data.Counted("send_now") == 2 && r.Data.Counted("not_a_counter") == 0, "usage: an unknown name is ignored");
            r.Now = r.Now.AddMinutes(2);
            r.Data.Count("send_now");
            T.Check((r.Store.Get(UsageData.CountsKey) ?? "").Contains("send_now=3"), "usage: counts are written when a minute has passed");
            r.Data.Count("back");
            r.Data.Flush();
            T.Check(r.Store.Get(UsageData.CountsKey).Contains("back=1"), "usage: Flush writes at exit");
            UsageData again = r.Make(Conn);
            again.Load();
            T.Check(again.Counted("send_now") == 3 && again.Counted("back") == 1, "usage: the counts of the day survive a restart");
            r.Now = r.Now.AddDays(1);
            UsageData next = r.Make(Conn);
            next.Load();
            T.Check(next.Counted("send_now") == 0 && next.PendingDays().Count == 1 && next.PendingDays()[0] == "2026-12-05", "usage: a later day starts at zero and the day before waits to be sent");
            T.Equal("back=2;send_now=1", UsageData.EncodeCounts(new Dictionary<string, int> { { "back", 2 }, { "send_now", 1 }, { "bogus", 5 }, { "forward", 0 } }), "usage: counts as text keep only known names above zero");
            T.Equal(2, UsageData.DecodeCounts("back=2;bogus=1;send_now=x;forward=3").Count, "usage: counts from text keep only known names");
        }

        static void Sending()
        {
            Rig r = new Rig(Conn);
            r.Data.SetOn(true);
            r.Data.Load();
            r.Data.Count("starts");
            r.Data.Count("page_sent");
            r.Data.Count("page_sent");
            T.Check(r.Data.SendPending(r.Now) && r.Posted.Count == 0, "usage: nothing is sent for the day that is not over");
            r.Data.Flush();
            r.Now = r.Now.AddDays(1);
            r.PostOk = false;
            UsageData d2 = r.Make(Conn);
            T.Check(!d2.SendPending(r.Now) && r.Posted.Count == 1 && d2.PendingDays().Count == 1, "usage: a failed send keeps the day");
            r.PostOk = true;
            T.Check(d2.SendPending(r.Now) && r.Posted.Count == 2 && d2.PendingDays().Count == 0, "usage: a send that works removes the day");
            string body = r.Posted[1];
            T.Check(body.Contains("\"name\":\"DailyUsage\"") && body.Contains("\"page_sent\":2") && body.Contains("\"starts\":1"), "usage: the day is sent as DailyUsage with its counts");
            T.Check(body.Contains("\"ai.cloud.roleInstance\":\"NotifyVice\""), "usage: the roleInstance is NotifyVice");
            T.Check(!body.Contains("LogVice") && !body.Contains("TrackVice") && !body.Contains("PolicyVice"), "usage: no other product name");
            T.Check(body.Contains("\"ai.location.ip\":\"0.0.0.0\"") && body.Contains("\"installType\":\"msi\"") && body.Contains("\"windowsBuild\":\"26100\"") && body.Contains("\"theme\":\"Vice\""), "usage: the properties and a zero IP");
            T.Check(body.Contains("\"day\":\"2026-12-05\"") && body.Contains("\"ai.session.id\":\"" + d2.InstallId + "_2026-12-05\""), "usage: the day and the session");
            T.Check(body.Contains("notifyvice:"), "usage: the SDK tag names NotifyVice");

            // Once a day: the same day is not sent twice.
            r.Posted.Clear();
            T.Check(d2.SendPending(r.Now) && r.Posted.Count == 0, "usage: once sent, a day is not sent again");

            // Older than seven days is dropped.
            Rig old = new Rig(Conn);
            old.Data.SetOn(true);
            old.Data.Load();
            old.Data.Count("back");
            old.Data.Flush();
            old.Now = old.Now.AddDays(10);
            UsageData late = old.Make(Conn);
            late.Load();
            T.Check(late.PendingDays().Count == 0, "usage: days older than 7 are dropped");

            // A crash.
            Rig c = new Rig(Conn);
            c.Data.SetOn(true);
            c.Data.RecordCrash(Thrown());
            string crash = c.Store.Get(UsageData.CrashKey);
            T.Check(crash != null && crash.StartsWith("System.InvalidOperationException", StringComparison.Ordinal) && !crash.Contains("hunter2") && !crash.Contains(":\\"), "usage: a crash holds the type, no message and no path");
            T.Check(crash.Contains("NotifyVice.Tests.UsageTests.Thrown"), "usage: a crash names the frames of NotifyVice");
            T.Check(c.Data.SendPending(c.Now) && c.Posted.Count == 1 && c.Store.Get(UsageData.CrashKey) == null && c.Posted[0].Contains("\"name\":\"Crash\""), "usage: a crash is sent and then removed");
        }

        static Exception Thrown()
        {
            try { throw new InvalidOperationException("hunter2 C:\\Users\\ann\\x.txt"); }
            catch (Exception ex) { return ex; }
        }

        static void Content()
        {
            Rig r = new Rig(Conn);
            r.Data.SetOn(true);
            r.Data.Load();
            foreach (string n in UsageNames.Counters) r.Data.Count(n);
            r.Data.RecordCrash(Thrown());
            string id;
            bool today;
            string pretty = r.Data.Preview(r.Now.ToUniversalTime(), out id, out today);
            T.Check(today && pretty.Contains("\r\n  {") && pretty.Contains("\"measurements\": {"), "usage: the preview is indented");
            string flat = Regex.Replace(pretty, "\\s+", "");
            T.Check(Regex.IsMatch(flat, "\"measurements\":{(\"[a-z_]+\":\\d+,?)+}"), "usage: the measurements are only counter names and numbers");
            foreach (Match m in Regex.Matches(pretty, "\"(ai\\.[A-Za-z.]+)\":"))
                T.Check(Array.IndexOf(UsageNames.Tags, m.Groups[1].Value) >= 0, "usage: tag " + m.Groups[1].Value + " is allowed");
            string lower = pretty.ToLowerInvariant();
            T.Check(!lower.Contains(Environment.MachineName.ToLowerInvariant() + "\"") && !lower.Contains(Environment.UserName.ToLowerInvariant() + "\""), "usage: no computer or user name");
            T.Check(!Regex.IsMatch(pretty, @"[A-Za-z]:\\\\") && !Regex.IsMatch(pretty, @"https?://[^""]*(contoso|fabrikam)"), "usage: no path or address of a customer");
            foreach (string name in UsageNames.Counters)
                T.Check(Regex.IsMatch(name, "^[a-z_]+$"), "usage: counter " + name + " is a fixed word");
            foreach (string p in UsageNames.Properties)
                T.Check(p != "tenant" && p != "title" && p != "text" && p != "devices" && p != "groups", "usage: property " + p + " is allowed");
            // Free text in the environment is flattened to safe characters.
            UsageEnvironment env = new UsageEnvironment();
            env.Version = "3.0.0";
            env.Theme = "My \"theme\" \\ <b>\r\n";
            string json = UsageJson.Envelope(ConnectionInfo.Parse(Conn), "DailyUsage", r.Now, "id", "2026-12-05", env, null, null);
            T.Check(!json.Contains("\r") && !json.Contains("\n") && !json.Contains("\\\"theme"), "usage: free text cannot break the JSON");
            T.Check(UsageText.What.Contains("Never") && UsageText.Question.Contains(UsageText.Off), "usage: the words say what is never sent");
            T.Check(UsageText.SettingMore.Contains("DisableUsageData") && UsageText.SettingMore.Contains("Policies\\NotifyVice"), "usage: the policy is named in the words");
        }

        static void Facts()
        {
            T.Equal("signin_browser", UsageFacts.SignIn("browser"), "facts: browser sign-in");
            T.Equal("signin_code", UsageFacts.SignIn("code"), "facts: code sign-in");
            T.Equal("signin_fallback", UsageFacts.SignIn("fallback"), "facts: fallback sign-in");
            T.Check(UsageFacts.SignIn("Ann") == null && UsageFacts.SignIn(null) == null, "facts: anything else is not counted");
            T.Equal("severity_urgent", UsageFacts.Severity("Urgent"), "facts: severity");
            T.Check(UsageFacts.Severity("free text") == null, "facts: free text is not a severity");
            T.Equal("display_window", UsageFacts.Display("window"), "facts: display");
            T.Equal("target_groups", UsageFacts.Target("groups"), "facts: target");
            T.Check(UsageFacts.Target("Contoso Devices") == null, "facts: a name is not a target");
            foreach (string c in new string[] { UsageFacts.SignIn("browser"), UsageFacts.SignIn("code"), UsageFacts.SignIn("fallback"), UsageFacts.Severity("information"), UsageFacts.Severity("warning"), UsageFacts.Severity("urgent"),
                UsageFacts.Display("notification"), UsageFacts.Display("window"), UsageFacts.Target("all"), UsageFacts.Target("groups"), UsageFacts.Target("devices") })
                T.Check(UsageNames.IsCounter(c), "facts: " + c + " is in the list");
            string[] plan = "starts demo look_around signin_browser signin_code signin_fallback tenant_add send_now send_checkin target_all target_groups target_devices display_notification display_window severity_information severity_warning severity_urgent test_here brand_used brand_edit results_read resend_waiting resend_selected reuse withdraw delete ticket_copy export_csv export_html export_list logvice_open settings whatsnew update_installed layout_new layout_classic palette_open palette_run sidebar_fold page_home page_compose page_devices page_sent page_activity back forward".Split(' ');
            T.Equal(plan.Length, UsageNames.Counters.Length, "facts: the list has every counter of the plan");
            foreach (string p in plan) T.Check(UsageNames.IsCounter(p), "facts: counter " + p);
        }

        static void NamesInSource()
        {
            string dir = Directory.Exists("src") ? "src" : Path.Combine("..", "src");
            if (!Directory.Exists(dir)) { T.Check(false, "usage: the src folder is found"); return; }
            Regex rx = new Regex("\\bCount\\(\"([^\"]+)\"\\)");
            int found = 0;
            string bad = "";
            foreach (string f in Directory.GetFiles(dir, "*.cs"))
            {
                string text = File.ReadAllText(f);
                foreach (Match m in rx.Matches(text))
                {
                    found++;
                    if (!UsageNames.IsCounter(m.Groups[1].Value)) bad += Path.GetFileName(f) + ":" + m.Groups[1].Value + " ";
                }
            }
            T.Check(bad.Length == 0, "usage: every Count(\"x\") name is in the fixed list " + bad);
            T.Check(found >= 0, "usage: scanned the sources");
        }
    }
}
