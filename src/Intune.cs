namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Threading;

    // What NotifyVice needs from a tenant. GraphTenant talks to Microsoft Graph, DemoTenant keeps everything in memory.
    public interface ITenantApi
    {
        string Label { get; }
        string Account { get; }
        List<Device> Devices(WaitHandle cancel);
        List<Group> Groups(string search);
        // The Windows devices in the groups: device members, and the devices of user members.
        List<Device> Members(List<Group> groups, List<Device> all, WaitHandle cancel);
        string Create(string displayName, string description, string detectionScript);
        void Assign(string scriptId, Target target, DateTime startUtc);
        // Runs the remediation on each device now. Returns the error for each device that failed, by device ID.
        Dictionary<string, string> Push(string scriptId, List<Device> devices, Action<int, int> progress, WaitHandle cancel);
        List<Sent> History(WaitHandle cancel);
        List<Receipt> RunStates(string scriptId, WaitHandle cancel);
        void Replace(string scriptId, string detectionScript);
        void Delete(string scriptId);
    }

    public sealed class GraphTenant : ITenantApi
    {
        readonly GraphSession g;
        readonly string label;

        public GraphTenant(GraphSession session, string tenantLabel)
        {
            g = session;
            label = tenantLabel;
        }

        public string Label
        {
            get { return string.IsNullOrEmpty(g.TenantName) ? label : g.TenantName; }
        }

        public string Account
        {
            get { return g.Account; }
        }

        public GraphSession Session
        {
            get { return g; }
        }

        public void ReadOrganization()
        {
            try
            {
                Dictionary<string, object> r = g.Get("organization?$select=id,displayName,verifiedDomains");
                foreach (Dictionary<string, object> o in Json.Items(r, "value"))
                {
                    g.TenantName = Json.Str(o, "displayName") ?? g.TenantName;
                    if (g.TenantId.Length == 0) g.TenantId = Json.Str(o, "id") ?? "";
                    string domains = Json.Serialize(Json.Get(o, "verifiedDomains"));
                    g.DefaultDomain = TenantLookup.DefaultDomain(domains) ?? g.DefaultDomain;
                    g.VerifiedDomains = TenantLookup.DomainNames(domains);
                    break;
                }
            }
            catch (GraphException) { }
        }

        public List<Device> Devices(WaitHandle cancel)
        {
            List<Device> list = new List<Device>();
            string path = "deviceManagement/managedDevices?$filter=" + Uri.EscapeDataString("operatingSystem eq 'Windows'") +
                "&$select=id,deviceName,userPrincipalName,userDisplayName,azureADDeviceId,operatingSystem,osVersion,model,managedDeviceOwnerType,joinType,lastSyncDateTime&$top=999";
            foreach (Dictionary<string, object> d in g.All(path, cancel))
            {
                Device x = new Device();
                x.Id = Json.Str(d, "id");
                x.Name = Json.Str(d, "deviceName") ?? x.Id;
                x.User = Json.Str(d, "userPrincipalName") ?? "";
                x.UserName = Json.Str(d, "userDisplayName") ?? "";
                x.EntraDeviceId = Json.Str(d, "azureADDeviceId") ?? "";
                x.Os = Json.Str(d, "operatingSystem") ?? "";
                x.OsVersion = Json.Str(d, "osVersion") ?? "";
                x.Model = Json.Str(d, "model") ?? "";
                x.Ownership = Json.Str(d, "managedDeviceOwnerType") ?? "";
                x.JoinType = JoinText(Json.Str(d, "joinType"));
                x.LastSyncUtc = Json.Time(d, "lastSyncDateTime");
                if (!string.IsNullOrEmpty(x.Id)) list.Add(x);
            }
            list.Sort(delegate (Device a, Device b) { return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase); });
            return list;
        }

        static string JoinText(string j)
        {
            switch (j)
            {
                case "azureADJoined": return "Entra joined";
                case "hybridAzureADJoined": return "Hybrid joined";
                case "azureADRegistered": return "Registered";
                default: return "";
            }
        }

        public List<Group> Groups(string search)
        {
            string q = (search ?? "").Trim().Replace("\"", "");
            string path = q.Length > 0
                ? "https://graph.microsoft.com/v1.0/groups?$search=" + Uri.EscapeDataString("\"displayName:" + q + "\"") + "&$select=id,displayName,description,groupTypes,securityEnabled&$top=100&$count=true"
                : "https://graph.microsoft.com/v1.0/groups?$filter=securityEnabled eq true&$select=id,displayName,description,groupTypes,securityEnabled&$top=200";
            List<Group> list = new List<Group>();
            Dictionary<string, object> r = g.Get(path);
            foreach (Dictionary<string, object> d in Json.Items(r, "value"))
            {
                Group x = new Group();
                x.Id = Json.Str(d, "id");
                x.Name = Json.Str(d, "displayName") ?? x.Id;
                x.Description = Json.Str(d, "description") ?? "";
                List<object> types = Json.Get(d, "groupTypes") as List<object>;
                x.Dynamic = types != null && types.Contains("DynamicMembership");
                if (!string.IsNullOrEmpty(x.Id)) list.Add(x);
            }
            list.Sort(delegate (Group a, Group b) { return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase); });
            return list;
        }

        public List<Device> Members(List<Group> groups, List<Device> all, WaitHandle cancel)
        {
            Dictionary<string, bool> entraIds = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, bool> users = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (Group grp in groups)
            {
                string path = "https://graph.microsoft.com/v1.0/groups/" + Uri.EscapeDataString(grp.Id) + "/transitiveMembers?$select=id,deviceId,userPrincipalName&$top=999";
                foreach (Dictionary<string, object> m in g.All(path, cancel))
                {
                    string type = Json.Str(m, "@odata.type") ?? "";
                    if (type.EndsWith(".device")) { string id = Json.Str(m, "deviceId"); if (!string.IsNullOrEmpty(id)) entraIds[id] = true; }
                    else if (type.EndsWith(".user")) { string upn = Json.Str(m, "userPrincipalName"); if (!string.IsNullOrEmpty(upn)) users[upn] = true; }
                }
            }
            return Pick(all, entraIds, users);
        }

        public static List<Device> Pick(List<Device> all, Dictionary<string, bool> entraIds, Dictionary<string, bool> users)
        {
            List<Device> list = new List<Device>();
            foreach (Device d in all)
            {
                if ((!string.IsNullOrEmpty(d.EntraDeviceId) && entraIds.ContainsKey(d.EntraDeviceId)) || (!string.IsNullOrEmpty(d.User) && users.ContainsKey(d.User))) list.Add(d);
            }
            return list;
        }

        public string Create(string displayName, string description, string detectionScript)
        {
            Dictionary<string, object> body = Json.Obj(
                "@odata.type", "#microsoft.graph.deviceHealthScript",
                "publisher", Meta.Publisher,
                "version", "1",
                "displayName", displayName,
                "description", description,
                "detectionScriptContent", DeviceScript.Base64(detectionScript),
                "remediationScriptContent", DeviceScript.Base64(DeviceScript.Remediation),
                "runAsAccount", "user",
                "enforceSignatureCheck", false,
                "runAs32Bit", false,
                "roleScopeTagIds", new List<object> { "0" },
                "detectionScriptParameters", new List<object>(),
                "remediationScriptParameters", new List<object>());
            Dictionary<string, object> r = g.Call("POST", "deviceManagement/deviceHealthScripts", body);
            string id = Json.Str(r, "id");
            if (string.IsNullOrEmpty(id)) throw new GraphException("Intune did not return the ID of the new remediation.");
            return id;
        }

        public void Assign(string scriptId, Target target, DateTime startUtc)
        {
            g.Call("POST", "deviceManagement/deviceHealthScripts/" + Uri.EscapeDataString(scriptId) + "/assign", AssignBody(target, startUtc));
        }

        public static Dictionary<string, object> AssignBody(Target target, DateTime startUtc)
        {
            DateTime local = startUtc.ToLocalTime();
            Dictionary<string, object> schedule = Json.Obj(
                "@odata.type", "#microsoft.graph.deviceHealthScriptRunOnceSchedule",
                "interval", 1L,
                "date", local.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                "time", local.ToString("HH:mm:00", CultureInfo.InvariantCulture),
                "useUtc", false);
            List<object> list = new List<object>();
            if (target.Kind == TargetKind.AllDevices)
            {
                list.Add(Json.Obj("target", Json.Obj("@odata.type", "#microsoft.graph.allDevicesAssignmentTarget"), "runRemediationScript", false, "runSchedule", schedule));
            }
            else
            {
                foreach (Group grp in target.Groups)
                    list.Add(Json.Obj("target", Json.Obj("@odata.type", "#microsoft.graph.groupAssignmentTarget", "groupId", grp.Id), "runRemediationScript", false, "runSchedule", schedule));
            }
            return Json.Obj("deviceHealthScriptAssignments", list);
        }

        public Dictionary<string, string> Push(string scriptId, List<Device> devices, Action<int, int> progress, WaitHandle cancel)
        {
            Dictionary<string, string> failed = new Dictionary<string, string>();
            int done = 0;
            for (int i = 0; i < devices.Count; i += 20)
            {
                if (cancel != null && cancel.WaitOne(0)) throw new OperationCanceledException();
                List<GraphSession.BatchItem> batch = new List<GraphSession.BatchItem>();
                for (int k = i; k < Math.Min(devices.Count, i + 20); k++)
                {
                    GraphSession.BatchItem b = new GraphSession.BatchItem();
                    b.Id = (k - i + 1).ToString(CultureInfo.InvariantCulture);
                    b.Method = "POST";
                    b.Url = "deviceManagement/managedDevices/" + Uri.EscapeDataString(devices[k].Id) + "/initiateOnDemandProactiveRemediation";
                    b.Body = Json.Obj("scriptPolicyId", scriptId);
                    batch.Add(b);
                }
                try { g.Batch(batch); }
                catch (GraphException ex) { foreach (GraphSession.BatchItem b in batch) { b.Status = 500; b.Error = ex.Message; } }
                for (int k = 0; k < batch.Count; k++)
                {
                    if (batch[k].Error != null) failed[devices[i + k].Id] = batch[k].Error;
                }
                done += batch.Count;
                if (progress != null) progress(done, devices.Count);
            }
            return failed;
        }

        public List<Sent> History(WaitHandle cancel)
        {
            List<Sent> list = new List<Sent>();
            foreach (Dictionary<string, object> d in g.All("deviceManagement/deviceHealthScripts?$select=id,displayName,description,publisher,createdDateTime", cancel))
            {
                string name = Json.Str(d, "displayName");
                if (!Meta.IsOurs(Json.Str(d, "publisher"), name)) continue;
                Sent s = new Sent();
                s.ScriptId = Json.Str(d, "id");
                s.DisplayName = name;
                s.Publisher = Json.Str(d, "publisher");
                s.Description = Json.Str(d, "description") ?? "";
                s.CreatedUtc = Json.Time(d, "createdDateTime");
                Meta.Read(s);
                list.Add(s);
            }
            list.Sort(delegate (Sent a, Sent b) { return Nullable.Compare(b.CreatedUtc, a.CreatedUtc); });
            return list;
        }

        public List<Receipt> RunStates(string scriptId, WaitHandle cancel)
        {
            List<Receipt> list = new List<Receipt>();
            string path = "deviceManagement/deviceHealthScripts/" + Uri.EscapeDataString(scriptId) +
                "/deviceRunStates?$select=id,detectionState,lastStateUpdateDateTime,preRemediationDetectionScriptOutput,preRemediationDetectionScriptError&$expand=managedDevice($select=id,deviceName,userPrincipalName)";
            foreach (Dictionary<string, object> d in g.All(path, cancel))
            {
                Dictionary<string, object> md = Json.Get(d, "managedDevice") as Dictionary<string, object>;
                Receipt r = new Receipt();
                r.DeviceId = Json.Str(md, "id") ?? DeviceIdFromStateId(Json.Str(d, "id"));
                r.DeviceName = Json.Str(md, "deviceName") ?? r.DeviceId;
                r.User = Json.Str(md, "userPrincipalName") ?? "";
                r.TimeUtc = Json.Time(d, "lastStateUpdateDateTime");
                DeviceScript.Read(r, Json.Str(d, "preRemediationDetectionScriptOutput"), Json.Str(d, "preRemediationDetectionScriptError"), Json.Str(d, "detectionState"));
                list.Add(r);
            }
            return list;
        }

        // A run state ID is the script ID and the device ID joined with a colon.
        public static string DeviceIdFromStateId(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            int i = id.LastIndexOf(':');
            return i >= 0 ? id.Substring(i + 1) : id;
        }

        public void Replace(string scriptId, string detectionScript)
        {
            g.Call("PATCH", "deviceManagement/deviceHealthScripts/" + Uri.EscapeDataString(scriptId),
                Json.Obj("@odata.type", "#microsoft.graph.deviceHealthScript", "detectionScriptContent", DeviceScript.Base64(detectionScript)));
        }

        public void Delete(string scriptId)
        {
            g.Call("DELETE", "deviceManagement/deviceHealthScripts/" + Uri.EscapeDataString(scriptId), null);
        }
    }
}
