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
            Branding();
        }

        static System.Drawing.Bitmap Noise(int w, int h)
        {
            System.Drawing.Bitmap b = new System.Drawing.Bitmap(w, h);
            Random r = new Random(7);
            for (int y = 0; y < h; y += 2)
                for (int x = 0; x < w; x += 2)
                    b.SetPixel(x, y, System.Drawing.Color.FromArgb(r.Next(256), r.Next(256), r.Next(256)));
            return b;
        }

        static void Branding()
        {
            byte[] icon, banner;
            using (System.Drawing.Bitmap src = Noise(800, 600)) icon = Brand.MakeIcon(src);
            using (System.Drawing.Bitmap src = Noise(1920, 1080)) banner = Brand.MakeBanner(src);
            T.Check(icon.Length <= Brand.IconMaxBytes, "icon is small enough: " + icon.Length);
            T.Check(banner.Length <= Brand.BannerMaxBytes, "banner is small enough: " + banner.Length);
            using (System.Drawing.Image i = Brand.Load(icon)) T.Check(i.Width == i.Height && i.Width <= Brand.IconSize, "icon is square");
            using (System.Drawing.Image b = Brand.Load(banner)) T.Check(Math.Abs(b.Width * 180 - b.Height * 364) < b.Width * 2, "banner has the hero shape");
            T.Check(System.Text.RegularExpressions.Regex.IsMatch(Brand.FileName(icon, ".png"), "^[0-9a-f]{16}\\.png$"), "image file name matches what the script accepts");
            T.Check(System.Text.RegularExpressions.Regex.IsMatch(Brand.FileName(banner, ".jpg"), "^[0-9a-f]{16}\\.jpg$"), "banner file name matches what the script accepts");

            Message m = Sample();
            m.Icon = icon;
            m.Banner = banner;
            m.BrandName = "Service desk";
            string script = DeviceScript.For(m);
            T.Check(script.Length < DeviceScript.MaxLength, "a branded message fits: " + script.Length);
            T.Check(script.Contains("Save-Image") && script.Contains("placement=\"\"hero\"\"") == false && script.Contains("placement=\"hero\""), "hero image in the notification");
            int i0 = script.IndexOf("$data = '") + 9;
            Dictionary<string, object> d = Json.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(script.Substring(i0, script.IndexOf('\'', i0) - i0)))) as Dictionary<string, object>;
            T.Check(script.Contains("$iconData = '" + Convert.ToBase64String(icon) + "'"), "icon in the script");
            T.Check(script.Contains("$bannerData = '" + Convert.ToBase64String(banner) + "'"), "banner in the script");
            T.Equal(Brand.FileName(banner, ".jpg"), Json.Str(d, "bannerFile"), "banner file name in the payload");
            T.Equal(false, Json.Get(d, "test"), "not a test");
            Message back = Message.FromJson(m.ToJson());
            T.Check(back.Icon != null && back.Icon.Length == icon.Length && back.BrandName == "Service desk", "brand kept for reuse");
            m.Body = new string((char)120, 2000);
            m.ExpiresUtc = DateTime.UtcNow.AddDays(1);
            T.Check(DeviceScript.For(m).Length < DeviceScript.MaxLength, "longest branded script length: " + DeviceScript.For(m).Length);
            T.Equal(0, m.Problems().Count, "longest text with icon and banner still fits");

            string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "nv-brands-" + Guid.NewGuid().ToString("N"));
            Brand b1 = new Brand();
            b1.Name = "Service desk";
            b1.Sender = "Contoso IT";
            b1.Icon = icon;
            b1.Banner = banner;
            b1.Save(root, null);
            List<Brand> all = Brand.LoadAll(root);
            T.Equal(1, all.Count, "brand saved");
            T.Equal("Contoso IT", all[0].Sender, "brand sender");
            T.Equal(banner.Length, all[0].Banner.Length, "brand banner");
            Brand b2 = new Brand();
            b2.Name = "Service desk";
            bool threw = false;
            try { b2.Save(root, null); }
            catch (InvalidOperationException) { threw = true; }
            T.Check(threw, "two brands cannot have the same name");
            all[0].Name = "Security";
            all[0].Save(root, all[0].Folder);
            all = Brand.LoadAll(root);
            T.Check(all.Count == 1 && all[0].Name == "Security", "brand renamed");
            System.IO.File.WriteAllText(System.IO.Path.Combine(all[0].Folder, "icon.png"), "not a picture");
            T.Check(Brand.LoadAll(root)[0].Icon == null, "a file that is not a picture is ignored");
            Brand.Remove(all[0].Folder);
            T.Equal(0, Brand.LoadAll(root).Count, "brand removed");
            System.IO.Directory.Delete(root, true);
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
            Message tm = w.Copy();
            tm.Test = true;
            T.Check(DeviceScript.For(tm).Contains("if (-not $message.test)"), "test messages skip the shown-once check");
            w.Style = "vice";
            T.Equal("vice", Message.FromJson(w.ToJson()).Style, "window style round trip");
            ConfirmPalette p = ConfirmPalette.For("vice", false, Severity.Urgent);
            T.Equal(Theme.Hex(0xFF4FB4).ToArgb(), p.Severity.ToArgb(), "vice urgent colour");
            T.Equal(Theme.Hex(0x191B20).ToArgb(), ConfirmPalette.For("system", true, Severity.Information).Bg.ToArgb(), "system style follows dark mode");
            T.Equal(Theme.Hex(0x111418).ToArgb(), ConfirmPalette.For("dark", false, Severity.Warning).OnSeverity.ToArgb(), "dark text on a light button");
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
            T.Equal(4, hist.Count, "demo history");
            Sent s = hist[0];
            Engine.Withdraw(api, s);
            Engine.Delete(api, "demo", s, true);
            T.Equal(3, api.History(null).Count, "deleted");
        }
    }
}
