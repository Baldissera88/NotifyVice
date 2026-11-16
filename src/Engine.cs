namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Text;
    using System.Threading;

    public sealed class SendResult
    {
        public string ScriptId;
        public int Targeted;
        public int Pushed;
        public bool Assigned;
        public readonly Dictionary<string, string> Failed = new Dictionary<string, string>();
        public readonly List<string> Notes = new List<string>();
    }

    public sealed class Activity
    {
        public DateTime TimeUtc = DateTime.UtcNow;
        public string Tenant = "";
        public string Action = "";
        public string Result = "";
        public bool Ok = true;
        public string User = Cli.UserName;
    }

    public static class Engine
    {
        // The devices a message goes to now.
        public static List<Device> Resolve(ITenantApi api, Target t, List<Device> all, WaitHandle cancel)
        {
            if (t.Kind == TargetKind.AllDevices) return new List<Device>(all);
            if (t.Kind == TargetKind.Devices) return new List<Device>(t.Devices);
            return api.Members(t.Groups, all, cancel);
        }

        // Creates the remediation, assigns it or runs it on each device, and keeps a copy of what was sent.
        // alsoAssign: for groups and all devices sent now, also assign it, so devices that are off get it when they check in.
        public static SendResult Send(ITenantApi api, string tenantKey, Message m, Target t, Delivery d, bool alsoAssign, List<Device> all, Action<string> status, WaitHandle cancel)
        {
            if (t.Kind == TargetKind.Devices && d == Delivery.NextCheckIn) throw new InvalidOperationException("Messages to single devices are sent now. Choose groups or all devices to send at the next check-in.");
            SendResult res = new SendResult();
            List<Device> devices = new List<Device>();
            if (d == Delivery.Now)
            {
                Say(status, t.Kind == TargetKind.Groups ? "Finding the devices in the groups…" : "Finding the devices…");
                devices = Resolve(api, t, all, cancel);
                if (devices.Count == 0 && !(alsoAssign && t.Kind != TargetKind.Devices)) throw new InvalidOperationException("No Windows devices were found for " + t.Describe() + ".");
            }
            res.Targeted = devices.Count;
            string by = api.Account;
            Say(status, "Creating the remediation in Intune…");
            res.ScriptId = api.Create(Meta.DisplayName(m), Meta.Description(m, t.Describe(), d, by), DeviceScript.For(m));
            Log(api.Label, "Created remediation " + res.ScriptId + " for message " + Quote(m.Title), "Created", true);
            SentStore.Save(tenantKey, res.ScriptId, m, t.Describe(), devices);

            if (t.Kind != TargetKind.Devices && (d == Delivery.NextCheckIn || alsoAssign))
            {
                Say(status, "Assigning it to " + t.Describe() + "…");
                try
                {
                    api.Assign(res.ScriptId, t, DateTime.UtcNow);
                    res.Assigned = true;
                    Log(api.Label, "Assigned message " + Quote(m.Title) + " to " + t.Describe() + " to run once", "Assigned", true);
                }
                catch (Exception ex)
                {
                    Log(api.Label, "Assign message " + Quote(m.Title) + " to " + t.Describe(), ex.Message, false);
                    if (d == Delivery.NextCheckIn) throw;
                    res.Notes.Add("It was not assigned, so devices that are off do not get it later: " + ex.Message);
                }
            }

            if (d == Delivery.Now && devices.Count > 0)
            {
                Dictionary<string, string> failed = api.Push(res.ScriptId, devices, delegate (int done, int total)
                {
                    Say(status, "Sending to devices: " + done + " of " + total + "…");
                }, cancel);
                foreach (KeyValuePair<string, string> kv in failed) res.Failed[kv.Key] = kv.Value;
                res.Pushed = devices.Count - failed.Count;
                Log(api.Label, "Ran message " + Quote(m.Title) + " on " + Txt.Plural(devices.Count, "device", "devices"),
                    res.Pushed + " sent" + (failed.Count > 0 ? ", " + failed.Count + " failed: " + First(failed) : ""), failed.Count == 0);
            }
            return res;
        }

        // Runs a sent message again on devices, such as those that have not reported yet.
        public static Dictionary<string, string> Resend(ITenantApi api, Sent s, List<Device> devices, Action<string> status, WaitHandle cancel)
        {
            Dictionary<string, string> failed = api.Push(s.ScriptId, devices, delegate (int done, int total)
            {
                Say(status, "Sending again: " + done + " of " + total + "…");
            }, cancel);
            Log(api.Label, "Ran message " + Quote(s.Title) + " again on " + Txt.Plural(devices.Count, "device", "devices"), (devices.Count - failed.Count) + " sent" + (failed.Count > 0 ? ", " + failed.Count + " failed" : ""), failed.Count == 0);
            return failed;
        }

        public static void Withdraw(ITenantApi api, Sent s)
        {
            api.Replace(s.ScriptId, DeviceScript.Withdrawn(s.Message != null ? s.Message.Id : ""));
            Log(api.Label, "Withdrew message " + Quote(s.Title), "Devices that have not shown it report it as withdrawn", true);
        }

        public static void Delete(ITenantApi api, string tenantKey, Sent s)
        {
            api.Delete(s.ScriptId);
            SentStore.Remove(tenantKey, s.ScriptId);
            Log(api.Label, "Deleted remediation " + s.ScriptId + " of message " + Quote(s.Title), "Deleted", true);
        }

        // Reads the results from Intune, and adds the devices that were sent the message but have not reported yet.
        public static void ReadReceipts(ITenantApi api, string tenantKey, Sent s, WaitHandle cancel)
        {
            List<Receipt> states = api.RunStates(s.ScriptId, cancel);
            SentStore.Record rec = SentStore.Load(tenantKey, s.ScriptId);
            if (rec != null)
            {
                if (rec.Message != null) s.Message = rec.Message;
                if (s.TargetText.Length == 0) s.TargetText = rec.Target;
            }
            Merge(s, states, rec != null ? rec.Devices : null);
        }

        public static void Merge(Sent s, List<Receipt> states, List<Device> targeted)
        {
            s.Receipts.Clear();
            Dictionary<string, Receipt> byId = new Dictionary<string, Receipt>(StringComparer.OrdinalIgnoreCase);
            foreach (Receipt r in states)
            {
                if (!string.IsNullOrEmpty(r.DeviceId)) byId[r.DeviceId] = r;
                s.Receipts.Add(r);
            }
            if (targeted != null)
            {
                foreach (Device d in targeted)
                {
                    Receipt r;
                    if (byId.TryGetValue(d.Id, out r))
                    {
                        r.Targeted = true;
                        if (string.IsNullOrEmpty(r.User)) r.User = d.User;
                        continue;
                    }
                    r = new Receipt();
                    r.DeviceId = d.Id;
                    r.DeviceName = d.Name;
                    r.User = d.User;
                    r.Targeted = true;
                    r.Result = ResultKind.Waiting;
                    s.Receipts.Add(r);
                }
                s.Targeted = targeted.Count;
            }
            s.Receipts.Sort(delegate (Receipt a, Receipt b)
            {
                int c = Order(a.Result).CompareTo(Order(b.Result));
                return c != 0 ? c : string.Compare(a.DeviceName, b.DeviceName, StringComparison.OrdinalIgnoreCase);
            });
            s.ReceiptsRead = true;
        }

        static int Order(ResultKind k)
        {
            switch (k)
            {
                case ResultKind.Failed: return 0;
                case ResultKind.Waiting: return 1;
                case ResultKind.NotAcknowledged: return 2;
                case ResultKind.NoUser: return 3;
                default: return 4;
            }
        }

        static void Say(Action<string> status, string text)
        {
            if (status != null) status(text);
        }

        static string First(Dictionary<string, string> d)
        {
            foreach (string v in d.Values) return v;
            return "";
        }

        static string Quote(string s)
        {
            return "\"" + Txt.Short(s, 80) + "\"";
        }

        static void Log(string tenant, string action, string result, bool ok)
        {
            Activity a = new Activity();
            a.Tenant = tenant ?? "";
            a.Action = action;
            a.Result = result;
            a.Ok = ok;
            ActivityLog.Write(a);
            Action<Activity> h = Logged;
            if (h != null) h(a);
        }

        public static event Action<Activity> Logged;
    }

    // A copy of each sent message and the devices it went to, so NotifyVice can show which devices have not reported yet.
    public static class SentStore
    {
        public sealed class Record
        {
            public Message Message;
            public string Target = "";
            public List<Device> Devices = new List<Device>();
        }

        public static bool Enabled = true;

        public static string Folder(string tenantKey)
        {
            StringBuilder b = new StringBuilder();
            foreach (char c in tenantKey ?? "") b.Append(char.IsLetterOrDigit(c) || c == '.' || c == '-' ? c : '_');
            return Path.Combine(ActivityLog.Folder, "Sent", b.Length > 0 ? b.ToString() : "default");
        }

        static string FileOf(string tenantKey, string scriptId)
        {
            Guid g;
            if (!Guid.TryParse(scriptId, out g)) return null;
            return Path.Combine(Folder(tenantKey), g.ToString("D") + ".json");
        }

        public static void Save(string tenantKey, string scriptId, Message m, string target, List<Device> devices)
        {
            if (!Enabled) return;
            string f = FileOf(tenantKey, scriptId);
            if (f == null) return;
            try
            {
                List<object> devs = new List<object>();
                foreach (Device d in devices) devs.Add(Json.Obj("id", d.Id, "name", d.Name, "user", d.User ?? ""));
                Directory.CreateDirectory(Path.GetDirectoryName(f));
                File.WriteAllText(f, Json.Serialize(Json.Obj("message", m.ToJson(), "target", target, "devices", devs)), new UTF8Encoding(false));
            }
            catch (Exception) { }
        }

        public static Record Load(string tenantKey, string scriptId)
        {
            string f = FileOf(tenantKey, scriptId);
            if (f == null || !Enabled) return null;
            try
            {
                if (!File.Exists(f)) return null;
                Dictionary<string, object> d = Json.Parse(File.ReadAllText(f, Encoding.UTF8)) as Dictionary<string, object>;
                if (d == null) return null;
                Record r = new Record();
                Dictionary<string, object> m = Json.Get(d, "message") as Dictionary<string, object>;
                if (m != null) r.Message = Message.FromJson(m);
                r.Target = Json.Str(d, "target") ?? "";
                foreach (Dictionary<string, object> x in Json.Items(d, "devices"))
                {
                    Device dev = new Device();
                    dev.Id = Json.Str(x, "id");
                    dev.Name = Json.Str(x, "name") ?? dev.Id;
                    dev.User = Json.Str(x, "user") ?? "";
                    if (!string.IsNullOrEmpty(dev.Id)) r.Devices.Add(dev);
                }
                return r;
            }
            catch (Exception) { return null; }
        }

        public static void Remove(string tenantKey, string scriptId)
        {
            string f = FileOf(tenantKey, scriptId);
            try { if (f != null && File.Exists(f)) File.Delete(f); } catch (Exception) { }
        }
    }

    public static class ActivityLog
    {
        static readonly object gate = new object();
        public static bool Enabled = true;

        public static string Folder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NotifyVice"); }
        }

        public static string FilePath
        {
            get { return Path.Combine(Folder, "NotifyVice.log"); }
        }

        public static string Line(Activity a)
        {
            DateTime local = a.TimeUtc.ToLocalTime();
            int bias = -(int)Math.Round(TimeZone.CurrentTimeZone.GetUtcOffset(local).TotalMinutes);
            string text = (a.Tenant.Length > 0 ? a.Tenant + ": " : "") + a.Action + ". " + (a.Ok ? "" : "Failed: ") + a.Result + " (by " + a.User + ")";
            return "<![LOG[" + text.Replace("]LOG]!>", "]LOG]") + "]LOG]!>" +
                "<time=\"" + local.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture) + (bias >= 0 ? "+" : "-") + Math.Abs(bias).ToString("000", CultureInfo.InvariantCulture) + "\" " +
                "date=\"" + local.ToString("MM-dd-yyyy", CultureInfo.InvariantCulture) + "\" component=\"NotifyVice\" context=\"\" type=\"" + (a.Ok ? "1" : "3") + "\" " +
                "thread=\"" + Thread.CurrentThread.ManagedThreadId.ToString(CultureInfo.InvariantCulture) + "\" file=\"\">";
        }

        public static void Write(Activity a)
        {
            if (!Enabled) return;
            try
            {
                lock (gate)
                {
                    Directory.CreateDirectory(Folder);
                    FileInfo fi = new FileInfo(FilePath);
                    if (fi.Exists && fi.Length > 2 * 1024 * 1024)
                    {
                        string old = Path.Combine(Folder, "NotifyVice.lo_");
                        if (File.Exists(old)) File.Delete(old);
                        File.Move(FilePath, old);
                    }
                    File.AppendAllText(FilePath, Line(a) + "\r\n", new UTF8Encoding(false));
                }
            }
            catch (Exception) { }
        }
    }
}

namespace NotifyVice
{
    using System;
    using System.Diagnostics;
    using System.IO;
    using System.Text;

    // Runs the device script on this PC as the signed-in user, the way Intune runs it. No tenant is needed.
    public static class LocalTest
    {
        public static Receipt Run(Message m)
        {
            Message t = m.Copy();
            t.Test = true;
            string folder = Path.Combine(Path.GetTempPath(), "NotifyVice");
            Directory.CreateDirectory(folder);
            string file = Path.Combine(folder, "test-" + t.Id + ".ps1");
            File.WriteAllText(file, DeviceScript.For(t), new UTF8Encoding(true));
            try
            {
                string ps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell", "v1.0", "powershell.exe");
                if (!File.Exists(ps)) throw new InvalidOperationException("Windows PowerShell was not found. Test on a Windows PC.");
                ProcessStartInfo si = new ProcessStartInfo(ps, "-NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + file + "\"");
                si.UseShellExecute = false;
                si.CreateNoWindow = true;
                si.RedirectStandardOutput = true;
                si.RedirectStandardError = true;
                si.StandardOutputEncoding = Encoding.UTF8;
                using (Process p = Process.Start(si))
                {
                    string err = "";
                    p.ErrorDataReceived += delegate (object s, DataReceivedEventArgs e) { if (e.Data != null) err += e.Data + "\n"; };
                    p.BeginErrorReadLine();
                    string output = p.StandardOutput.ReadToEnd();
                    if (!p.WaitForExit((t.WaitMinutes + 2) * 60000))
                    {
                        try { p.Kill(); } catch (Exception) { }
                    }
                    Receipt r = new Receipt();
                    r.DeviceName = Environment.MachineName;
                    r.User = Cli.UserName;
                    DeviceScript.Read(r, output, err, p.HasExited && p.ExitCode == 0 ? "success" : "fail");
                    if (r.Result == ResultKind.Waiting) r.Result = ResultKind.Failed;
                    return r;
                }
            }
            finally
            {
                try { File.Delete(file); } catch (Exception) { }
            }
        }
    }
}
