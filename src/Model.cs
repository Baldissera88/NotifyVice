namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Text;

    public enum Severity
    {
        Information,
        Warning,
        Urgent
    }

    public enum Display
    {
        // A Windows notification that goes to the notification center when it is closed.
        Notification,
        // A window on top of other windows that stays until the user presses the button.
        Window
    }

    public enum TargetKind
    {
        AllDevices,
        Groups,
        Devices
    }

    public enum Delivery
    {
        // Run remediation on each device, as the Run remediation device action does. Devices get it within minutes.
        Now,
        // Assign the remediation to run once. Devices get it when they check in for remediations.
        NextCheckIn
    }

    public sealed class Message
    {
        public string Id = Guid.NewGuid().ToString("N").Substring(0, 12);
        public string Title = "";
        public string Body = "";
        public Severity Severity = Severity.Information;
        public Display Display = Display.Notification;
        public string Sender = "";
        public string LinkText = "";
        public string LinkUrl = "";
        public DateTime ExpiresUtc = DateTime.UtcNow.AddDays(1);
        public int WaitMinutes = 15;
        // Colours of the window: system follows the Windows app mode, or light, dark or vice.
        public string Style = "system";
        public string BrandName = "";
        public byte[] Icon;
        public byte[] Banner;
        // A test on this PC: shown every time, and not remembered as seen.
        public bool Test;

        public List<string> Problems()
        {
            List<string> p = new List<string>();
            if (Title.Trim().Length == 0) p.Add("Write a title.");
            if (Body.Trim().Length == 0) p.Add("Write the message.");
            if (Title.Length > 120) p.Add("The title is longer than 120 characters.");
            if (Body.Length > 2000) p.Add("The message is longer than 2000 characters.");
            if (LinkUrl.Trim().Length > 0 && !IsWebLink(LinkUrl.Trim())) p.Add("The link must start with https:// or http://.");
            if (ExpiresUtc <= DateTime.UtcNow.AddMinutes(5)) p.Add("Show until must be at least 5 minutes from now.");
            if (WaitMinutes < 1 || WaitMinutes > 50) p.Add("Wait for the button between 1 and 50 minutes.");
            if (p.Count == 0 && DeviceScript.For(this).Length > DeviceScript.MaxLength) p.Add("The message with its icon and banner is too large for a remediation. Shorten the text or use a smaller banner.");
            return p;
        }

        public static bool IsWebLink(string s)
        {
            Uri u;
            return Uri.TryCreate(s, UriKind.Absolute, out u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp);
        }

        public Dictionary<string, object> ToJson()
        {
            return Json.Obj(
                "id", Id,
                "title", Title.Trim(),
                "body", Body.Trim(),
                "severity", Severity.ToString().ToLowerInvariant(),
                "display", Display.ToString().ToLowerInvariant(),
                "sender", Sender.Trim(),
                "linkText", LinkText.Trim(),
                "linkUrl", LinkUrl.Trim(),
                "expires", ExpiresUtc,
                "waitMinutes", (long)WaitMinutes,
                "style", Style,
                "brand", BrandName,
                "icon", Icon != null ? Convert.ToBase64String(Icon) : "",
                "banner", Banner != null ? Convert.ToBase64String(Banner) : "");
        }

        public static Message FromJson(Dictionary<string, object> d)
        {
            Message m = new Message();
            m.Id = Json.Str(d, "id") ?? m.Id;
            m.Title = Json.Str(d, "title") ?? "";
            m.Body = Json.Str(d, "body") ?? "";
            m.Sender = Json.Str(d, "sender") ?? "";
            m.LinkText = Json.Str(d, "linkText") ?? "";
            m.LinkUrl = Json.Str(d, "linkUrl") ?? "";
            DateTime? e = Json.Time(d, "expires");
            if (e.HasValue) m.ExpiresUtc = e.Value;
            long? w = Json.Long(Json.Get(d, "waitMinutes"));
            if (w.HasValue) m.WaitMinutes = (int)w.Value;
            m.Style = Json.Str(d, "style") ?? "system";
            m.BrandName = Json.Str(d, "brand") ?? "";
            m.Icon = Bytes(Json.Str(d, "icon"));
            m.Banner = Bytes(Json.Str(d, "banner"));
            m.Severity = Parse(Json.Str(d, "severity"), Severity.Information);
            m.Display = Parse(Json.Str(d, "display"), Display.Notification);
            return m;
        }

        static byte[] Bytes(string b64)
        {
            if (string.IsNullOrEmpty(b64)) return null;
            try { return Convert.FromBase64String(b64); }
            catch (FormatException) { return null; }
        }

        static T Parse<T>(string s, T fallback) where T : struct
        {
            T v;
            return s != null && Enum.TryParse(s, true, out v) ? v : fallback;
        }

        public Message Copy()
        {
            Message m = FromJson(ToJson());
            m.Id = Guid.NewGuid().ToString("N").Substring(0, 12);
            return m;
        }
    }

    public sealed class Tenant
    {
        public string Name = "";
        // A tenant ID or a domain such as contoso.onmicrosoft.com.
        public string Id = "";
        public string Sender = "";
        public string ClientId = "";

        public string Key
        {
            get { return Id.Trim().ToLowerInvariant(); }
        }

        public string Label
        {
            get { return Name.Trim().Length > 0 ? Name.Trim() : Id.Trim(); }
        }

        public static List<Tenant> Load()
        {
            List<Tenant> list = new List<Tenant>();
            List<object> l = Json.Parse(Prefs.Get("Tenants", "[]") ?? "[]") as List<object>;
            if (l == null) return list;
            foreach (object o in l)
            {
                Dictionary<string, object> d = o as Dictionary<string, object>;
                if (d == null) continue;
                Tenant t = new Tenant();
                t.Name = Json.Str(d, "name") ?? "";
                t.Id = Json.Str(d, "id") ?? "";
                t.Sender = Json.Str(d, "sender") ?? "";
                t.ClientId = Json.Str(d, "clientId") ?? "";
                if (t.Id.Trim().Length > 0) list.Add(t);
            }
            return list;
        }

        public static void Save(List<Tenant> list)
        {
            List<object> l = new List<object>();
            foreach (Tenant t in list) l.Add(Json.Obj("name", t.Name, "id", t.Id, "sender", t.Sender, "clientId", t.ClientId));
            Prefs.Set("Tenants", Json.Serialize(l));
        }

        public static bool IsValidId(string s)
        {
            s = (s ?? "").Trim();
            if (s.Length == 0 || s.Length > 255) return false;
            Guid g;
            if (Guid.TryParse(s, out g)) return true;
            foreach (char c in s) if (!(char.IsLetterOrDigit(c) || c == '.' || c == '-')) return false;
            return s.Contains(".");
        }
    }

    public sealed class Device
    {
        public string Id;
        public string Name;
        public string User;
        public string UserName;
        public string EntraDeviceId;
        public string Os;
        public string OsVersion;
        public string Model;
        public string Ownership;
        public string JoinType;
        public DateTime? LastSyncUtc;

        public override string ToString()
        {
            return Name ?? Id;
        }
    }

    public sealed class Group
    {
        public string Id;
        public string Name;
        public string Description;
        public bool Dynamic;

        public override string ToString()
        {
            return Name ?? Id;
        }
    }

    public sealed class Target
    {
        public TargetKind Kind = TargetKind.Devices;
        public readonly List<Group> Groups = new List<Group>();
        public readonly List<Device> Devices = new List<Device>();

        public string Describe()
        {
            switch (Kind)
            {
                case TargetKind.AllDevices: return "all Windows devices";
                case TargetKind.Groups:
                    if (Groups.Count == 1) return "group " + Groups[0].Name;
                    return Groups.Count + " groups";
                default:
                    if (Devices.Count == 1) return Devices[0].Name;
                    return Devices.Count + " devices";
            }
        }

        public bool IsEmpty
        {
            get { return (Kind == TargetKind.Groups && Groups.Count == 0) || (Kind == TargetKind.Devices && Devices.Count == 0); }
        }
    }

    public enum ResultKind
    {
        Waiting,
        Shown,
        Acknowledged,
        NotAcknowledged,
        AlreadyShown,
        Expired,
        Withdrawn,
        NoUser,
        Failed
    }

    // One device's answer to a message: what the script on the device reported.
    public sealed class Receipt
    {
        public string DeviceId;
        public string DeviceName;
        public string User;
        public ResultKind Result = ResultKind.Waiting;
        public DateTime? TimeUtc;
        public string Output = "";
        public bool Targeted;

        public string ResultText
        {
            get { return Text(Result); }
        }

        public static string Text(ResultKind r)
        {
            switch (r)
            {
                case ResultKind.Shown: return "Shown";
                case ResultKind.Acknowledged: return "Read";
                case ResultKind.NotAcknowledged: return "Not confirmed";
                case ResultKind.AlreadyShown: return "Shown before";
                case ResultKind.Expired: return "Expired";
                case ResultKind.Withdrawn: return "Withdrawn";
                case ResultKind.NoUser: return "Nobody signed in";
                case ResultKind.Failed: return "Failed";
                default: return "Waiting";
            }
        }

        public bool Reached
        {
            get { return Result == ResultKind.Shown || Result == ResultKind.Acknowledged || Result == ResultKind.NotAcknowledged || Result == ResultKind.AlreadyShown; }
        }
    }

    // A message that was sent: a remediation in Intune that NotifyVice created.
    public sealed class Sent
    {
        public string ScriptId;
        public string DisplayName;
        public string Description;
        public DateTime? CreatedUtc;
        public Message Message;
        public string TargetText = "";
        public string Delivery = "";
        public string By = "";
        public bool Withdrawn;
        // The publisher of the remediation in Intune. Null when it is not known.
        public string Publisher;
        // True for a message that was deleted from Intune by the clean-up: it is shown from the copy on this PC.
        public bool Deleted;
        public DateTime? DeletedUtc;
        public int Targeted;
        public readonly List<Receipt> Receipts = new List<Receipt>();
        public bool ReceiptsRead;

        public string Title
        {
            get { return Message != null && Message.Title.Length > 0 ? Message.Title : Meta.TitleFromName(DisplayName); }
        }

        public int Count(ResultKind k)
        {
            int n = 0;
            foreach (Receipt r in Receipts) if (r.Result == k) n++;
            return n;
        }

        public int ReachedCount
        {
            get
            {
                int n = 0;
                foreach (Receipt r in Receipts) if (r.Reached) n++;
                return n;
            }
        }

        public string Summary
        {
            get
            {
                if (!ReceiptsRead) return "";
                List<string> parts = new List<string>();
                int reached = ReachedCount, read = Count(ResultKind.Acknowledged), waiting = Count(ResultKind.Waiting), failed = Count(ResultKind.Failed);
                parts.Add(reached + " reached");
                if (read > 0) parts.Add(read + " read");
                if (waiting > 0) parts.Add(waiting + " waiting");
                if (failed > 0) parts.Add(failed + " failed");
                return string.Join(", ", parts.ToArray());
            }
        }
    }

    // What NotifyVice writes in the description of the remediation, so every admin sees what was sent.
    public static class Meta
    {
        public const string Publisher = "NotifyVice";
        public const string Prefix = "NotifyVice | ";
        const string Marker = "NotifyVice data: ";

        public static string DisplayName(Message m)
        {
            string t = m.Title.Trim().Replace("\r", " ").Replace("\n", " ");
            if (t.Length > 80) t = t.Substring(0, 79) + "…";
            return Prefix + t + " | " + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        }

        public static string TitleFromName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            string s = name.StartsWith(Prefix) ? name.Substring(Prefix.Length) : name;
            int i = s.LastIndexOf(" | ", StringComparison.Ordinal);
            return i > 0 ? s.Substring(0, i) : s;
        }

        public static bool IsOurs(string publisher, string name)
        {
            return string.Equals(publisher, Publisher, StringComparison.OrdinalIgnoreCase) || (name != null && name.StartsWith(Prefix, StringComparison.Ordinal));
        }

        // True when the description holds the data NotifyVice wrote, so the expiry of the message is known.
        public static bool HasData(Sent s)
        {
            return s != null && DataOf(s.Description) != null;
        }

        // The data NotifyVice wrote: the last line that starts with the marker, when it is one complete JSON object.
        // Text typed by a person (a group name, the sender) can never make a line of its own, see Plain.
        static Dictionary<string, object> DataOf(string description)
        {
            string d = description ?? "";
            int i = d.LastIndexOf("\n" + Marker, StringComparison.Ordinal);
            int start;
            if (i >= 0) start = i + 1 + Marker.Length;
            else if (d.StartsWith(Marker, StringComparison.Ordinal)) start = Marker.Length;
            else return null;
            bool complete;
            Dictionary<string, object> o = Json.Parse(d.Substring(start), out complete) as Dictionary<string, object>;
            return complete ? o : null;
        }

        // Text for the readable part of the description: no line breaks and no copy of the marker.
        static string Plain(string text)
        {
            string t = (text ?? "").Replace("\r", " ").Replace("\n", " ");
            while (t.IndexOf(Marker, StringComparison.Ordinal) >= 0) t = t.Replace(Marker, "");
            return t;
        }

        public static string Description(Message m, string target, Delivery d, string by)
        {
            StringBuilder b = new StringBuilder();
            b.Append("A message from NotifyVice, shown to the signed-in user. ");
            b.Append("Sent ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            if (!string.IsNullOrEmpty(by)) b.Append(" by ").Append(Plain(by));
            b.Append(" to ").Append(Plain(target)).Append(". ");
            b.Append("Shown until ").Append(m.ExpiresUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)).Append(". ");
            b.Append("It can be deleted when it has expired.\n");
            b.Append(Marker).Append(Json.Serialize(Json.Obj(
                "v", 1L,
                "id", m.Id,
                "title", m.Title.Trim(),
                "severity", m.Severity.ToString().ToLowerInvariant(),
                "display", m.Display.ToString().ToLowerInvariant(),
                "expires", m.ExpiresUtc,
                "target", target,
                "delivery", d == NotifyVice.Delivery.Now ? "now" : "checkin",
                "by", by ?? "")));
            return b.ToString();
        }

        // Fills a Sent from the description NotifyVice wrote.
        public static void Read(Sent s)
        {
            Dictionary<string, object> o = DataOf(s.Description);
            if (o == null) return;
            Message m = new Message();
            m.Id = Json.Str(o, "id") ?? m.Id;
            m.Title = Json.Str(o, "title") ?? "";
            DateTime? e = Json.Time(o, "expires");
            if (e.HasValue) m.ExpiresUtc = e.Value;
            Severity sev;
            if (Enum.TryParse(Json.Str(o, "severity") ?? "", true, out sev)) m.Severity = sev;
            Display dis;
            if (Enum.TryParse(Json.Str(o, "display") ?? "", true, out dis)) m.Display = dis;
            if (s.Message == null) s.Message = m;
            s.TargetText = Json.Str(o, "target") ?? "";
            s.Delivery = Json.Str(o, "delivery") == "checkin" ? "At next check-in" : "Now";
            s.By = Json.Str(o, "by") ?? "";
        }
    }

    public static class Txt
    {
        public static string Short(string s, int max)
        {
            if (s == null) return "";
            s = s.Replace("\r", " ").Replace("\n", " ");
            return s.Length <= max ? s : s.Substring(0, Math.Max(0, max - 1)) + "…";
        }

        public static string Local(DateTime? utc)
        {
            if (!utc.HasValue) return "";
            return utc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }

        public static string LocalShort(DateTime? utc)
        {
            if (!utc.HasValue) return "";
            return utc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        }

        public static string Ago(DateTime? utc, DateTime nowUtc)
        {
            if (!utc.HasValue) return "";
            TimeSpan d = nowUtc - utc.Value;
            if (d.TotalMinutes < 1) return "just now";
            if (d.TotalMinutes < 60) return ((int)d.TotalMinutes).ToString(CultureInfo.InvariantCulture) + " min ago";
            if (d.TotalHours < 24) return ((int)d.TotalHours).ToString(CultureInfo.InvariantCulture) + " h ago";
            int days = (int)d.TotalDays;
            return days.ToString(CultureInfo.InvariantCulture) + (days == 1 ? " day ago" : " days ago");
        }

        public static string Plural(int n, string one, string many)
        {
            return n.ToString(CultureInfo.InvariantCulture) + " " + (n == 1 ? one : many);
        }
    }
}
