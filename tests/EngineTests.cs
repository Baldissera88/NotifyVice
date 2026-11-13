namespace NotifyVice.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Text;

    public static class EngineTests
    {
        public static void Run()
        {
            JsonRoundTrip();
            ScriptCarriesMessage();
            ReceiptLines();
            MetaRoundTrip();
            AssignBody();
            MessageChecks();
            StateIds();
            DemoSend();
            DemoGroupsAtCheckIn();
            DemoWithdrawAndDelete();
        }

        static void JsonRoundTrip()
        {
            string s = Json.Serialize(Json.Obj("a", "x\"y\\z\n<&>", "b", 5L, "c", true, "d", null, "e", new List<object> { "1", 2L }));
            Dictionary<string, object> d = Json.Parse(s) as Dictionary<string, object>;
            T.Check(d != null, "JSON parses back");
            T.Equal("x\"y\\z\n<&>", Json.Str(d, "a"), "string with quotes, backslash, newline and markup");
            T.Equal(5L, Json.Long(Json.Get(d, "b")), "number");
            T.Equal(true, Json.Get(d, "c"), "boolean");
            T.Check(!s.Contains("<"), "markup characters are escaped");
            T.Equal("2026-11-13T10:00:00Z", Json.Str(Json.Parse(Json.Serialize(Json.Obj("t", new DateTime(2026, 11, 13, 10, 0, 0, DateTimeKind.Utc)))) as Dictionary<string, object>, "t"), "dates are written in UTC");
        }

        static Message Sample()
        {
            Message m = new Message();
            m.Title = "Planned restart \"tonight\" 22:00 æøå";
            m.Body = "Save your work.\r\nThe PC restarts at 22:00. <b>not bold</b> & 'quotes'";
            m.Sender = "Contoso IT";
            m.LinkText = "Read more";
            m.LinkUrl = "https://status.contoso.dk/?a=1&b=2";
            m.Severity = Severity.Warning;
            m.ExpiresUtc = new DateTime(2026, 11, 14, 12, 0, 0, DateTimeKind.Utc);
            return m;
        }

        static void ScriptCarriesMessage()
        {
            Message m = Sample();
            string script = DeviceScript.For(m);
            T.Check(script.Contains("# NotifyVice message " + m.Id), "script names the message");
            T.Check(!script.Contains("{DATA}") && !script.Contains("{ID}"), "placeholders are replaced");
            T.Check(script.Contains("\r\n") && !script.Replace("\r\n", "").Contains("\n"), "script has Windows line endings");
            int i = script.IndexOf("$data = '") + 9;
            string b64 = script.Substring(i, script.IndexOf('\'', i) - i);
            Dictionary<string, object> d = Json.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(b64))) as Dictionary<string, object>;
            T.Check(d != null, "payload is base64 JSON");
            T.Equal(m.Title, Json.Str(d, "title"), "payload title keeps quotes and Danish letters");
            T.Equal("Save your work.\nThe PC restarts at 22:00. <b>not bold</b> & 'quotes'", Json.Str(d, "body"), "payload body");
            T.Equal("warning", Json.Str(d, "severity"), "payload severity");
            T.Equal("notification", Json.Str(d, "display"), "payload display");
            T.Equal(DeviceScript.UnixSeconds(m.ExpiresUtc), Json.Long(Json.Get(d, "expires")), "payload expiry in Unix seconds");
            T.Equal(1794657600L, DeviceScript.UnixSeconds(m.ExpiresUtc), "Unix seconds");
            Message w = Sample();
            w.Display = Display.Window;
            w.WaitMinutes = 20;
            string ws = DeviceScript.For(w);
            T.Check(ws.Contains("Show-Window") && ws.Contains("$message.waitMinutes") && ws.Contains("Get-Palette"), "window script");
            w.Style = "vice";
            T.Equal("vice", Message.FromJson(w.ToJson()).Style, "window style round trip");
            Palette p = Palette.For("vice", false, Severity.Urgent);
            T.Equal(Theme.Hex(0xFF4FB4).ToArgb(), p.Severity.ToArgb(), "vice urgent colour");
            T.Equal(Theme.Hex(0x191B20).ToArgb(), Palette.For("system", true, Severity.Information).Bg.ToArgb(), "system style follows dark mode");
            T.Equal(Theme.Hex(0x111418).ToArgb(), Palette.For("dark", false, Severity.Warning).OnSeverity.ToArgb(), "dark text on a light button");
            string wd = DeviceScript.Withdrawn("abc123");
            T.Check(wd.Contains("NotifyVice abc123: Withdrawn") && wd.Contains("History.Remove('abc123', 'NotifyVice', 'NotifyVice')"), "withdrawn script");
            T.Check(Encoding.UTF8.GetString(Convert.FromBase64String(DeviceScript.Base64(script))) == script, "base64 of the script");
        }

        static void ReceiptLines()
        {
            Receipt r = new Receipt();
            DeviceScript.Read(r, "NotifyVice 1a2b: Acknowledged; user=CONTOSO\\anna; at=2026-11-13T10:15:00Z", "", "success");
            T.Equal(ResultKind.Acknowledged, r.Result, "acknowledged");
            T.Equal("CONTOSO\\anna", r.User, "user from the line");
            T.Equal(new DateTime(2026, 11, 13, 10, 15, 0, DateTimeKind.Utc), r.TimeUtc.Value.ToUniversalTime(), "time from the line");
            r = new Receipt();
            DeviceScript.Read(r, "NotifyVice 1a2b: NotAcknowledged; user=CONTOSO\\anna; at=2026-11-13T10:15:00Z; closed after 15 min", null, "success");
            T.Equal(ResultKind.NotAcknowledged, r.Result, "not acknowledged");
            r = new Receipt();
            DeviceScript.Read(r, "NotifyVice 1a2b: Failed; user=CONTOSO\\anna; at=2026-11-13T10:15:00Z; Exception from HRESULT: 0x803E0105", "", "fail");
            T.Equal(ResultKind.Failed, r.Result, "failed");
            T.Check(r.Output.Contains("0x803E0105"), "output kept");
            r = new Receipt();
            DeviceScript.Read(r, "NotifyVice 1a2b: AlreadyShown; user=CONTOSO\\anna; at=2026-11-13T10:15:00Z; first=2026-11-13T09:00:00Z", "", "success");
            T.Equal(ResultKind.AlreadyShown, r.Result, "already shown");
            T.Check(r.Reached, "already shown counts as reached");
            r = new Receipt();
            DeviceScript.Read(r, "NotifyVice 1a2b: NoUser; user=NT AUTHORITY\\SYSTEM; at=2026-11-13T10:15:00Z", "", "success");
            T.Equal(ResultKind.NoUser, r.Result, "no user");
            r = new Receipt();
            DeviceScript.Read(r, "", "At line:3 char:1 something broke", "scriptError");
            T.Equal(ResultKind.Failed, r.Result, "script error without a line");
            r = new Receipt();
            DeviceScript.Read(r, null, null, "pending");
            T.Equal(ResultKind.Waiting, r.Result, "pending");
        }

        static void MetaRoundTrip()
        {
            Message m = Sample();
            Sent s = new Sent();
            s.DisplayName = Meta.DisplayName(m);
            s.Description = Meta.Description(m, "group NV - Finance", Delivery.NextCheckIn, "admin@contoso.dk");
            Meta.Read(s);
            T.Check(s.DisplayName.StartsWith(Meta.Prefix), "display name prefix");
            T.Equal(m.Title, Meta.TitleFromName(s.DisplayName), "title from the display name");
            T.Equal(m.Title, s.Message.Title, "title from the description");
            T.Equal("group NV - Finance", s.TargetText, "target from the description");
            T.Equal("At next check-in", s.Delivery, "delivery from the description");
            T.Equal("admin@contoso.dk", s.By, "sender from the description");
            T.Equal(Severity.Warning, s.Message.Severity, "severity from the description");
            T.Equal(m.ExpiresUtc, s.Message.ExpiresUtc, "expiry from the description");
            T.Check(Meta.IsOurs("NotifyVice", "x") && Meta.IsOurs("Someone", Meta.Prefix + "x") && !Meta.IsOurs("Microsoft", "Restart"), "which remediations are NotifyVice's");
            Message back = Message.FromJson(m.ToJson());
            T.Equal(m.Body.Trim(), back.Body, "message JSON round trip");
            T.Equal(m.LinkUrl, back.LinkUrl, "link round trip");
            T.Check(m.Copy().Id != m.Id, "a copy gets a new ID");
        }

        static void AssignBody()
        {
            Target t = new Target();
            t.Kind = TargetKind.Groups;
            Group g = new Group();
            g.Id = "11111111-2222-3333-4444-555555555555";
            g.Name = "G";
            t.Groups.Add(g);
            string json = Json.Serialize(GraphTenant.AssignBody(t, DateTime.UtcNow));
            T.Check(json.Contains("\"groupId\":\"11111111-2222-3333-4444-555555555555\""), "group assignment");
            T.Check(json.Contains("deviceHealthScriptRunOnceSchedule") && json.Contains("\"runRemediationScript\":false"), "run once, detection only");
            t.Kind = TargetKind.AllDevices;
            T.Check(Json.Serialize(GraphTenant.AssignBody(t, DateTime.UtcNow)).Contains("allDevicesAssignmentTarget"), "all devices assignment");
        }

        static void MessageChecks()
        {
            Message m = new Message();
            T.Equal(2, m.Problems().Count, "empty title and text");
            m.Title = "x";
            m.Body = "y";
            T.Equal(0, m.Problems().Count, "a short message is fine");
            m.LinkUrl = "javascript:alert(1)";
            T.Equal(1, m.Problems().Count, "only web links");
            m.LinkUrl = "https://contoso.dk";
            m.ExpiresUtc = DateTime.UtcNow;
            T.Equal(1, m.Problems().Count, "expiry in the past");
            T.Check(Tenant.IsValidId("contoso.onmicrosoft.com") && Tenant.IsValidId("72f988bf-86f1-41af-91ab-2d7cd011db47") && !Tenant.IsValidId("contoso") && !Tenant.IsValidId("a b.com") && !Tenant.IsValidId("../x.com/"), "tenant IDs");
        }

        static void StateIds()
        {
            T.Equal("dev-1", GraphTenant.DeviceIdFromStateId("script-1:dev-1"), "device ID from a run state ID");
            List<Device> all = new List<Device>();
            Device a = new Device(); a.Id = "1"; a.EntraDeviceId = "e1"; a.User = "u1@x"; all.Add(a);
            Device b = new Device(); b.Id = "2"; b.EntraDeviceId = "e2"; b.User = "u2@x"; all.Add(b);
            Device c = new Device(); c.Id = "3"; c.EntraDeviceId = "e3"; c.User = ""; all.Add(c);
            Dictionary<string, bool> ids = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase); ids["E3"] = true;
            Dictionary<string, bool> users = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase); users["U1@X"] = true;
            List<Device> got = GraphTenant.Pick(all, ids, users);
            T.Equal(2, got.Count, "devices from device members and user members");
        }

        static void DemoSend()
        {
            DemoTenant api = new DemoTenant();
            api.Fast = true;
            List<Device> all = api.Devices(null);
            Message m = Sample();
            m.ExpiresUtc = DateTime.UtcNow.AddDays(1);
            Target t = new Target();
            t.Kind = TargetKind.Devices;
            t.Devices.AddRange(all.GetRange(0, 10));
            SendResult r = Engine.Send(api, "demo", m, t, Delivery.Now, true, all, null, null);
            T.Check(r.ScriptId != null, "a remediation was created");
            T.Equal(10, r.Pushed + r.Failed.Count, "every device was sent to");
            T.Check(!r.Assigned, "single devices are not assigned");
            Sent s = null;
            foreach (Sent x in api.History(null)) if (x.ScriptId == r.ScriptId) s = x;
            T.Check(s != null, "the message is in the history");
            T.Equal(m.Title, s.Title, "history title");
            Engine.Merge(s, api.RunStates(r.ScriptId, null), t.Devices);
            T.Equal(10, s.Receipts.Count, "a receipt per device");
            T.Check(s.ReachedCount > 0, "devices reported");
            bool threw = false;
            try { Engine.Send(api, "demo", m, t, Delivery.NextCheckIn, false, all, null, null); }
            catch (InvalidOperationException) { threw = true; }
            T.Check(threw, "single devices cannot be sent at check-in");
        }

        static void DemoGroupsAtCheckIn()
        {
            DemoTenant api = new DemoTenant();
            api.Fast = true;
            List<Device> all = api.Devices(null);
            Target t = new Target();
            t.Kind = TargetKind.Groups;
            t.Groups.Add(api.Groups("Copenhagen")[0]);
            List<Device> members = Engine.Resolve(api, t, all, null);
            T.Check(members.Count > 0 && members.TrueForAll(delegate (Device d) { return d.Name.Contains("-CPH-"); }), "group members");
            Message m = Sample();
            m.ExpiresUtc = DateTime.UtcNow.AddDays(1);
            SendResult r = Engine.Send(api, "demo", m, t, Delivery.NextCheckIn, false, all, null, null);
            T.Check(r.Assigned && r.Pushed == 0, "assigned, not pushed");
            SendResult r2 = Engine.Send(api, "demo", m.Copy(), t, Delivery.Now, true, all, null, null);
            T.Check(r2.Assigned && r2.Pushed == members.Count, "pushed to members and assigned");
        }

        static void DemoWithdrawAndDelete()
        {
            DemoTenant api = new DemoTenant();
            api.Fast = true;
            List<Sent> hist = api.History(null);
            T.Equal(3, hist.Count, "demo history");
            Sent s = hist[0];
            Engine.Withdraw(api, s);
            Engine.Delete(api, "demo", s);
            T.Equal(2, api.History(null).Count, "deleted");
        }
    }
}
