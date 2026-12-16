namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Threading;

    // A tenant in memory for /demo, screenshots and tests. Devices answer a few seconds after a message is sent.
    public sealed class DemoTenant : ITenantApi
    {
        sealed class Script
        {
            public Sent Sent;
            public string Detection;
            public readonly Dictionary<string, DateTime> PushedUtc = new Dictionary<string, DateTime>();
            public readonly List<Receipt> Seeded = new List<Receipt>();
        }

        readonly List<Device> devices = new List<Device>();
        readonly List<Group> groups = new List<Group>();
        readonly Dictionary<string, List<string>> members = new Dictionary<string, List<string>>();
        readonly List<Script> scripts = new List<Script>();
        readonly object gate = new object();
        public int Delay = 250;
        public bool Fast;

        public DemoTenant()
        {
            string[] sites = { "CPH", "AAR", "ODE", "STO" };
            string[] people = { "anna.holm", "jonas.berg", "maria.lund", "peter.kjaer", "sofie.dahl", "lars.moeller", "emma.vang", "oliver.friis", "ida.skov", "mads.thomsen", "freja.nielsen", "noah.lind", "clara.bak", "william.krog", "laura.juhl", "victor.hald" };
            string[] models = { "Latitude 7450", "EliteBook 840 G11", "ThinkPad T14 Gen 5", "Surface Laptop 6", "OptiPlex 7020" };
            DateTime now = DateTime.UtcNow;
            for (int i = 0; i < 48; i++)
            {
                Device d = new Device();
                d.Id = DemoGuid(1, i);
                d.EntraDeviceId = DemoGuid(2, i);
                bool desk = i % 9 == 4;
                d.Name = (desk ? "DT-" : "LT-") + sites[i % sites.Length] + "-" + (1100 + i * 37 % 900).ToString(CultureInfo.InvariantCulture);
                if (i % 11 != 7)
                {
                    string p = people[i % people.Length];
                    d.User = p + "@contoso.dk";
                    d.UserName = Cap(p.Split('.')[0]) + " " + Cap(p.Split('.')[1]);
                }
                else d.User = d.UserName = "";
                d.Os = "Windows";
                d.OsVersion = i % 5 == 0 ? "10.0.22631.4460" : "10.0.26100.2314";
                d.Model = models[i % models.Length];
                d.Ownership = "company";
                d.JoinType = i % 3 == 0 ? "Hybrid joined" : "Entra joined";
                d.LastSyncUtc = now.AddMinutes(-(i * 53 % 600)).AddDays(i % 13 == 12 ? -21 : 0);
                devices.Add(d);
            }
            AddGroup("NV - All laptops", "Every company laptop", true, delegate (Device d) { return d.Name.StartsWith("LT-"); });
            AddGroup("NV - Copenhagen", "Devices in the Copenhagen office", true, delegate (Device d) { return d.Name.Contains("-CPH-"); });
            AddGroup("NV - Aarhus", "Devices in the Aarhus office", true, delegate (Device d) { return d.Name.Contains("-AAR-"); });
            AddGroup("NV - Pilot users", "Users in the pilot ring", false, delegate (Device d) { return d.Name.EndsWith("1") || d.Name.EndsWith("8"); });
            AddGroup("NV - Finance", "Finance department", false, delegate (Device d) { return d.User.StartsWith("maria") || d.User.StartsWith("peter") || d.User.StartsWith("ida"); });
            AddGroup("Windows 11 24H2", "Devices on Windows 11 24H2", true, delegate (Device d) { return d.OsVersion.StartsWith("10.0.26100"); });

            Seed("Restart for Windows updates tonight", "Your PC restarts tonight to finish the Windows updates. Save your work before you leave.", Severity.Warning, Display.Notification, "all Windows devices", -2, 46, false);
            Seed("New VPN client on Monday", "Cisco Secure Client replaces AnyConnect on Monday. You do not need to do anything. The VPN icon changes.", Severity.Information, Display.Notification, "group NV - All laptops", -30, 38, false);
            Seed("Phishing mails about pay slips", "Do not open mails about pay slips from outside the company today. Report them with the Report button in Outlook.", Severity.Urgent, Display.Window, "group NV - Finance", -75, 9, true);
            // Sent ten days ago and expired nine days ago, so Clean up expired has something to show.
            Seed("Printer maintenance on Friday", "The printers on floor 2 are serviced on Friday morning. Use the printers on floor 3 until noon.", Severity.Information, Display.Notification, "all Windows devices", -14400, 31, false);
        }

        static string Cap(string s)
        {
            return s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
        }

        static string DemoGuid(int kind, int i)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:x8}-{1:x4}-4{2:x3}-8{3:x3}-{4:x12}", 0x5eed0000 + kind, i * 31 % 65536, i % 4096, (i * 7) % 4096, 0x1000 + (long)i * 104729);
        }

        void AddGroup(string name, string desc, bool dynamic, Func<Device, bool> rule)
        {
            Group g = new Group();
            g.Id = DemoGuid(3, groups.Count);
            g.Name = name;
            g.Description = desc;
            g.Dynamic = dynamic;
            groups.Add(g);
            List<string> ids = new List<string>();
            foreach (Device d in devices) if (rule(d)) ids.Add(d.Id);
            members[g.Id] = ids;
        }

        void Seed(string title, string body, Severity sev, Display disp, string target, int minutesAgo, int count, bool window)
        {
            Message m = new Message();
            m.Title = title;
            m.Body = body;
            m.Severity = sev;
            m.Display = disp;
            m.Sender = "Contoso IT";
            m.ExpiresUtc = DateTime.UtcNow.AddMinutes(minutesAgo).AddDays(1);
            Script s = new Script();
            s.Sent = new Sent();
            s.Sent.ScriptId = DemoGuid(4, scripts.Count);
            s.Sent.DisplayName = Meta.Prefix + title + " | " + DateTime.Now.AddMinutes(minutesAgo).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            s.Sent.Description = Meta.Description(m, target, Delivery.Now, "admin@contoso.dk");
            s.Sent.CreatedUtc = DateTime.UtcNow.AddMinutes(minutesAgo);
            s.Sent.Message = m;
            s.Detection = DeviceScript.For(m);
            for (int i = 0; i < count && i < devices.Count; i++)
            {
                Device d = devices[(i * 5 + scripts.Count) % devices.Count];
                Receipt r = Answer(d, i, m, s.Sent.CreatedUtc.Value.AddMinutes(1 + i % 9), window);
                r.Targeted = true;
                s.Seeded.Add(r);
            }
            scripts.Add(s);
        }

        Receipt Answer(Device d, int i, Message m, DateTime at, bool window)
        {
            Receipt r = new Receipt();
            r.DeviceId = d.Id;
            r.DeviceName = d.Name;
            r.User = d.User;
            r.TimeUtc = at;
            string user = string.IsNullOrEmpty(d.User) ? "" : "CONTOSO\\" + d.User.Split('@')[0];
            if (d.LastSyncUtc.HasValue && DateTime.UtcNow - d.LastSyncUtc.Value > TimeSpan.FromDays(14))
            {
                r.Result = ResultKind.Waiting;
                r.TimeUtc = null;
                return r;
            }
            string status;
            if (string.IsNullOrEmpty(d.User)) status = "NoUser";
            else if (i % 17 == 16) status = "Failed";
            else if (window) status = i % 4 == 3 ? "NotAcknowledged" : "Acknowledged";
            else status = "Shown";
            string line = "NotifyVice " + m.Id + ": " + status + "; user=" + (status == "NoUser" ? "NT AUTHORITY\\SYSTEM" : user) + "; at=" + at.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture) +
                (status == "Failed" ? "; Exception from HRESULT: 0x803E0105" : status == "NotAcknowledged" ? "; closed after " + m.WaitMinutes + " min" : "");
            DeviceScript.Read(r, line, null, status == "Failed" ? "fail" : "success");
            if (status == "NoUser") r.User = d.User;
            return r;
        }

        void Wait()
        {
            if (!Fast) Thread.Sleep(Delay);
        }

        public string Label
        {
            get { return "Contoso (demo)"; }
        }

        public string Account
        {
            get { return "admin@contoso.dk"; }
        }

        public List<Device> Devices(WaitHandle cancel)
        {
            Wait();
            return new List<Device>(devices);
        }

        public List<Group> Groups(string search)
        {
            Wait();
            List<Group> list = new List<Group>();
            foreach (Group g in groups) if (string.IsNullOrEmpty(search) || g.Name.IndexOf(search.Trim(), StringComparison.OrdinalIgnoreCase) >= 0) list.Add(g);
            return list;
        }

        public List<Device> Members(List<Group> gs, List<Device> all, WaitHandle cancel)
        {
            Wait();
            Dictionary<string, bool> ids = new Dictionary<string, bool>();
            foreach (Group g in gs)
            {
                List<string> l;
                if (members.TryGetValue(g.Id, out l)) foreach (string id in l) ids[id] = true;
            }
            List<Device> list = new List<Device>();
            foreach (Device d in all) if (ids.ContainsKey(d.Id)) list.Add(d);
            return list;
        }

        public string Create(string displayName, string description, string detectionScript)
        {
            Wait();
            lock (gate)
            {
                Script s = new Script();
                s.Sent = new Sent();
                s.Sent.ScriptId = Guid.NewGuid().ToString("D");
                s.Sent.DisplayName = displayName;
                s.Sent.Description = description;
                s.Sent.CreatedUtc = DateTime.UtcNow;
                s.Detection = detectionScript;
                scripts.Add(s);
                return s.Sent.ScriptId;
            }
        }

        Script Find(string id)
        {
            foreach (Script s in scripts) if (s.Sent.ScriptId == id) return s;
            throw new GraphException("Not found: the remediation " + id + " does not exist.", 404);
        }

        public void Assign(string scriptId, Target target, DateTime startUtc)
        {
            Wait();
            lock (gate)
            {
                Script s = Find(scriptId);
                List<Device> list = target.Kind == TargetKind.AllDevices ? devices : Members(target.Groups, devices, null);
                // Devices that check in later: about a third report within the demo.
                DateTime now = DateTime.UtcNow;
                for (int i = 0; i < list.Count; i++)
                {
                    if (i % 3 != 0 || s.PushedUtc.ContainsKey(list[i].Id)) continue;
                    s.PushedUtc[list[i].Id] = now.AddSeconds(20 + i);
                }
            }
        }

        public Dictionary<string, string> Push(string scriptId, List<Device> list, Action<int, int> progress, WaitHandle cancel)
        {
            Dictionary<string, string> failed = new Dictionary<string, string>();
            int done = 0;
            for (int i = 0; i < list.Count; i += 20)
            {
                Wait();
                lock (gate)
                {
                    Script s = Find(scriptId);
                    for (int k = i; k < Math.Min(list.Count, i + 20); k++)
                    {
                        Device d = list[k];
                        if (d.LastSyncUtc.HasValue && DateTime.UtcNow - d.LastSyncUtc.Value > TimeSpan.FromDays(30)) failed[d.Id] = "The device has not checked in for 30 days.";
                        else s.PushedUtc[d.Id] = DateTime.UtcNow;
                        done++;
                    }
                }
                if (progress != null) progress(done, list.Count);
            }
            return failed;
        }

        public List<Sent> History(WaitHandle cancel)
        {
            Wait();
            List<Sent> list = new List<Sent>();
            lock (gate)
            {
                foreach (Script s in scripts)
                {
                    Sent x = new Sent();
                    x.ScriptId = s.Sent.ScriptId;
                    x.DisplayName = s.Sent.DisplayName;
                    x.Publisher = Meta.Publisher;
                    x.Description = s.Sent.Description;
                    x.CreatedUtc = s.Sent.CreatedUtc;
                    x.Message = s.Sent.Message;
                    x.Withdrawn = s.Detection.Contains("withdrawn.");
                    Meta.Read(x);
                    list.Add(x);
                }
            }
            list.Sort(delegate (Sent a, Sent b) { return Nullable.Compare(b.CreatedUtc, a.CreatedUtc); });
            return list;
        }

        public List<Receipt> RunStates(string scriptId, WaitHandle cancel)
        {
            Wait();
            lock (gate)
            {
                Script s = Find(scriptId);
                List<Receipt> list = new List<Receipt>(s.Seeded);
                Message m = MessageOf(s);
                bool window = m.Display == Display.Window;
                bool withdrawn = s.Detection.Contains("withdrawn.");
                DateTime now = DateTime.UtcNow;
                int i = 0;
                foreach (Device d in devices)
                {
                    DateTime pushed;
                    if (!s.PushedUtc.TryGetValue(d.Id, out pushed)) continue;
                    i++;
                    DateTime at = pushed.AddSeconds(Fast ? 0 : 3 + (i * 7 % 23));
                    if (at > now) continue;
                    Receipt r;
                    if (withdrawn)
                    {
                        r = new Receipt();
                        r.DeviceId = d.Id;
                        r.DeviceName = d.Name;
                        r.User = d.User;
                        DeviceScript.Read(r, "NotifyVice " + m.Id + ": Withdrawn; user=CONTOSO\\x; at=" + at.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture), null, "success");
                    }
                    else r = Answer(d, i, m, at, window);
                    if (r.Result != ResultKind.Waiting) list.Add(r);
                }
                return list;
            }
        }

        static Message MessageOf(Script s)
        {
            if (s.Sent.Message != null) return s.Sent.Message;
            Sent x = new Sent();
            x.Description = s.Sent.Description;
            Meta.Read(x);
            return x.Message ?? new Message();
        }

        public void Replace(string scriptId, string detectionScript)
        {
            Wait();
            lock (gate) Find(scriptId).Detection = detectionScript;
        }

        public void Delete(string scriptId)
        {
            Wait();
            lock (gate) scripts.Remove(Find(scriptId));
        }
    }
}
