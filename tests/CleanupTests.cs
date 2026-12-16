namespace NotifyVice.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;

    public static class CleanupTests
    {
        static readonly DateTime Now = new DateTime(2027, 3, 20, 12, 0, 0, DateTimeKind.Utc);

        public static void Run()
        {
            Days();
            Selection();
            ArchiveRoundTrip();
            DeleteWithDemo();
            Safety();
            DeleteOne();
            DemoKeepsNothing();
            PolicyText();
        }

        static Sent Make(string title, double expiredDaysAgo, string publisher, bool data)
        {
            Message m = new Message();
            m.Title = title;
            m.Body = "Body of " + title;
            m.ExpiresUtc = Now.AddDays(-expiredDaysAgo);
            Sent s = new Sent();
            s.ScriptId = Guid.NewGuid().ToString("D");
            s.DisplayName = publisher == Meta.Publisher ? Meta.Prefix + title + " | 2027-03-01 10:00" : title;
            s.Publisher = publisher;
            s.Description = data ? Meta.Description(m, "all Windows devices", Delivery.Now, "admin@contoso.dk") : "Something else";
            s.CreatedUtc = m.ExpiresUtc.AddDays(-1);
            s.Message = m;
            s.TargetText = "all Windows devices";
            s.By = "admin@contoso.dk";
            s.Delivery = "Now";
            return s;
        }

        static void Days()
        {
            MemoryRegistry reg = new MemoryRegistry();
            MemorySettingStore st = new MemorySettingStore();
            T.Equal(7, Cleanup.Days(st, reg), "cleanup: 7 days when nothing is set");
            st.Set("CleanupDays", "14");
            T.Equal(14, Cleanup.Days(st, reg), "cleanup: the saved choice");
            st.Set("CleanupDays", "0");
            T.Equal(0, Cleanup.Days(st, reg), "cleanup: 0 is off");
            st.Set("CleanupDays", "10");
            T.Equal(7, Cleanup.Days(st, reg), "cleanup: a value that Settings does not offer is the default");
            st.Set("CleanupDays", "soon");
            T.Equal(7, Cleanup.Days(st, reg), "cleanup: text is the default");
            st.Set("CleanupDays", "30");
            reg.Set(NotifyPolicy.Key, "CleanupDays", "3");
            T.Equal(3, Cleanup.Days(st, reg), "cleanup: the policy wins over the saved choice");
            reg.Set(NotifyPolicy.Key, "CleanupDays", "0");
            T.Equal(0, Cleanup.Days(st, reg), "cleanup: the policy 0 turns it off");
            reg.Set(NotifyPolicy.Key, "CleanupDays", "45");
            T.Equal(45, Cleanup.Days(st, reg), "cleanup: the policy can be any number of days");
            reg.Set(NotifyPolicy.Key, "CleanupDays", "-1");
            T.Check(Cleanup.PolicyDays(reg) == null, "cleanup: a negative policy is not set");
            reg.Set(NotifyPolicy.Key, "CleanupDays", "9999");
            T.Check(Cleanup.PolicyDays(reg) == null, "cleanup: a policy over 365 is not set");
            T.Equal(30, Cleanup.Days(st, reg), "cleanup: an invalid policy leaves the saved choice");
            reg.Set(NotifyPolicy.Key, "CleanupDays", "abc");
            T.Check(Cleanup.PolicyDays(reg) == null, "cleanup: a policy that is not a number is not set");
            T.Check(Cleanup.PolicyDays(null) == null && Cleanup.Days(null, null) == 7, "cleanup: no store and no registry");
            T.Equal("7", SettingsCatalog.Find("cleanup").Defaults[0], "cleanup: the setting default is 7");
            T.Equal("CleanupDays", SettingsCatalog.Find("cleanup").Keys[0], "cleanup: the setting key");
            T.Equal(SettingsCatalog.Messages, SettingsCatalog.Find("cleanup").Page, "cleanup: the setting is on New messages");
        }

        static void Selection()
        {
            Sent old = Make("Old", 10, Meta.Publisher, true);
            Sent recent = Make("Recent", 3, Meta.Publisher, true);
            Sent edge = Make("Edge", 7, Meta.Publisher, true);
            Sent live = Make("Live", -2, Meta.Publisher, true);
            Sent foreign = Make("Foreign", 30, "Contoso", true);
            Sent nodata = Make(Meta.Prefix + "No data", 30, Meta.Publisher, false);
            Sent gone = Make("Gone", 30, Meta.Publisher, true);
            gone.Deleted = true;
            Sent byName = Make("By name", 20, null, true);
            byName.DisplayName = Meta.Prefix + "By name | 2027-03-01 10:00";
            Sent nomsg = Make("No message", 20, Meta.Publisher, true);
            nomsg.Message = null;
            List<Sent> all = new List<Sent> { recent, live, foreign, nodata, gone, old, edge, byName, nomsg };

            List<Sent> due = Cleanup.Due(all, 7, Now);
            T.Equal(2, due.Count, "cleanup: 7 days finds the old message and the one that has no publisher but our name");
            T.Check(due.Contains(old) && due.Contains(byName), "cleanup: the right ones are due");
            T.Check(due[0] == byName, "cleanup: the oldest expiry comes first");
            T.Check(!Cleanup.IsDue(edge, 7, Now), "cleanup: exactly 7 days is not more than 7 days");
            T.Check(Cleanup.IsDue(edge, 3, Now), "cleanup: 3 days catches it");
            T.Check(!Cleanup.IsDue(recent, 7, Now), "cleanup: expired 3 days ago waits for 7");
            T.Check(Cleanup.IsDue(recent, 2, Now), "cleanup: expired 3 days ago is due after 2");
            T.Equal(0, Cleanup.Due(all, 0, Now).Count, "cleanup: Off finds nothing");
            T.Equal(0, Cleanup.Due(all, -3, Now).Count, "cleanup: a negative number of days finds nothing");
            T.Check(!Cleanup.IsDue(live, 3, Now), "cleanup: a message that is still shown is never due");
            T.Check(!Cleanup.IsDue(foreign, 3, Now), "cleanup: a remediation of another publisher is never due");
            T.Check(!Cleanup.IsDue(nodata, 3, Now), "cleanup: no data in the description means the expiry is not known");
            T.Check(!Cleanup.IsDue(gone, 3, Now), "cleanup: a message that was deleted is not due again");
            T.Check(!Cleanup.IsDue(nomsg, 3, Now), "cleanup: no message means no expiry");
            T.Check(!Cleanup.IsDue(null, 3, Now), "cleanup: null is not due");

            List<Sent> exp = Cleanup.Expired(all, Now);
            T.Equal(4, exp.Count, "cleanup: the window lists every expired message of ours");
            T.Check(exp.Contains(recent) && exp.Contains(edge) && exp.Contains(old) && exp.Contains(byName), "cleanup: expired list");
            T.Check(!exp.Contains(live) && !exp.Contains(foreign) && !exp.Contains(gone), "cleanup: not the live, foreign or deleted");
            T.Equal(0, Cleanup.Expired(null, Now).Count, "cleanup: no list");
            Sent kept = Make("Kept", 10, Meta.Publisher, true);
            kept.Deleted = true;
            kept.DeletedUtc = Now;
            kept.ReceiptsRead = true;
            string ticket = TicketText.For(kept, null, "Contoso", "3.1.0");
            T.Check(ticket.Contains("Status: Deleted from Intune"), "cleanup: the ticket says the message was deleted from Intune");
            T.Check(Exporter.Html(kept, null, "Contoso", "3.1.0").Contains("Deleted from Intune"), "cleanup: the HTML report says it too");
            T.Check(!TicketText.For(old, null, "Contoso", "3.1.0").Contains("Deleted from Intune"), "cleanup: a live message does not");
            T.Equal("Deleted 3 expired messages from Intune.", Cleanup.DeletedText(3), "cleanup: text");
            T.Equal("Deleted 1 expired message from Intune.", Cleanup.DeletedText(1), "cleanup: text for one");
            T.Equal("Cleaned up 2 expired messages from Intune.", Cleanup.CleanedText(2), "cleanup: automatic text");
        }

        static string TempRoot()
        {
            string dir = Path.Combine(Path.GetTempPath(), "nv-cleanup-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        static void ArchiveRoundTrip()
        {
            string root = TempRoot();
            SentStore.Root = root;
            SentStore.Enabled = true;
            try
            {
                Sent s = Make("Printer maintenance", 10, Meta.Publisher, true);
                Message full = s.Message;
                List<Device> devs = new List<Device>();
                for (int i = 0; i < 3; i++)
                {
                    Device d = new Device();
                    d.Id = "dev-" + i;
                    d.Name = "LT-" + i;
                    d.User = "user" + i + "@contoso.dk";
                    devs.Add(d);
                }
                SentStore.Save("Contoso.OnMicrosoft.com", s.ScriptId, full, s.TargetText, devs);
                Receipt r1 = new Receipt();
                r1.DeviceId = "dev-0";
                r1.DeviceName = "LT-0";
                r1.User = "user0@contoso.dk";
                r1.Result = ResultKind.Acknowledged;
                r1.TimeUtc = Now.AddDays(-9);
                r1.Output = "NotifyVice abc: Acknowledged; user=CONTOSO\\user0\r\nsecond line that is not kept";
                Receipt r2 = new Receipt();
                r2.DeviceId = "dev-1";
                r2.DeviceName = "LT-1";
                r2.Result = ResultKind.Failed;
                r2.Output = new string('x', 900);
                Engine.Merge(s, new List<Receipt> { r1, r2 }, devs);
                T.Equal(3, s.Receipts.Count, "archive: two reported and one waiting");

                T.Check(SentStore.SaveResults("Contoso.OnMicrosoft.com", s), "archive: the results are kept");
                T.Equal(0, SentStore.LoadDeleted("Contoso.OnMicrosoft.com", null).Count, "archive: a message that is still in Intune is not listed as deleted");
                T.Check(SentStore.MarkDeleted("Contoso.OnMicrosoft.com", s, Now), "archive: marked as deleted");

                List<Sent> back = SentStore.LoadDeleted("Contoso.OnMicrosoft.com", null);
                T.Equal(1, back.Count, "archive: one deleted message");
                Sent b = back[0];
                T.Check(b.Deleted && b.DeletedUtc.HasValue && b.ReceiptsRead, "archive: deleted and read");
                T.Equal(s.ScriptId, b.ScriptId, "archive: the remediation ID is the file name");
                T.Equal("Printer maintenance", b.Title, "archive: title");
                T.Equal("Body of Printer maintenance", b.Message.Body, "archive: the full text is kept from the send");
                T.Equal("all Windows devices", b.TargetText, "archive: to");
                T.Equal("admin@contoso.dk", b.By, "archive: by");
                T.Equal("Now", b.Delivery, "archive: delivery");
                T.Check(b.CreatedUtc.HasValue && Math.Abs((b.CreatedUtc.Value - s.CreatedUtc.Value).TotalSeconds) < 2, "archive: sent time");
                T.Check(Math.Abs((b.Message.ExpiresUtc - full.ExpiresUtc).TotalSeconds) < 2, "archive: until");
                T.Equal(3, b.Receipts.Count, "archive: every receipt");
                Receipt got = null, failed = null, waiting = null;
                foreach (Receipt r in b.Receipts)
                {
                    if (r.DeviceId == "dev-0") got = r;
                    else if (r.DeviceId == "dev-1") failed = r;
                    else waiting = r;
                }
                T.Check(got != null && got.Result == ResultKind.Acknowledged && got.DeviceName == "LT-0" && got.User == "user0@contoso.dk", "archive: device, user and result");
                T.Check(got != null && got.TimeUtc.HasValue && Math.Abs((got.TimeUtc.Value - r1.TimeUtc.Value).TotalSeconds) < 2, "archive: time of the result");
                T.Check(got != null && got.Output == "NotifyVice abc: Acknowledged; user=CONTOSO\\user0", "archive: only the first line of the output");
                T.Check(failed != null && failed.Result == ResultKind.Failed && failed.Output.Length == SentStore.OutputChars, "archive: a long output is cut");
                T.Check(waiting != null && waiting.Result == ResultKind.Waiting && waiting.Targeted && waiting.DeviceName == "LT-2", "archive: a device that did not report is kept as waiting");
                T.Equal(1, b.Count(ResultKind.Failed), "archive: the summary counts work");

                T.Equal(0, SentStore.LoadDeleted("Contoso.OnMicrosoft.com", new List<string> { s.ScriptId.ToUpperInvariant() }).Count, "archive: a message that is back in the list is skipped");
                T.Equal(0, SentStore.LoadDeleted("Other tenant", null).Count, "archive: another tenant has its own folder");
                SentStore.Record rec = SentStore.Load("Contoso.OnMicrosoft.com", s.ScriptId);
                T.Check(rec != null && rec.Devices.Count == 3 && rec.Message != null && rec.DeletedUtc.HasValue, "archive: the old copy is still read the same way");

                // A message sent from another PC has no copy: the results alone make one.
                Sent other = Make("From another PC", 12, Meta.Publisher, true);
                other.Message.Body = "";
                Engine.Merge(other, new List<Receipt> { r1 }, null);
                T.Check(SentStore.SaveResults("Contoso.OnMicrosoft.com", other) && SentStore.MarkDeleted("Contoso.OnMicrosoft.com", other, Now), "archive: a message without a copy");
                T.Equal(2, SentStore.LoadDeleted("Contoso.OnMicrosoft.com", null).Count, "archive: two now");
                T.Equal("From another PC", SentStore.LoadDeleted("Contoso.OnMicrosoft.com", new List<string> { s.ScriptId })[0].Title, "archive: title from the meta");

                SentStore.Remove("Contoso.OnMicrosoft.com", s.ScriptId);
                T.Equal(1, SentStore.LoadDeleted("Contoso.OnMicrosoft.com", null).Count, "archive: removed from the list");

                // A corrupt file is skipped.
                string bad = Path.Combine(SentStore.Folder("Contoso.OnMicrosoft.com"), Guid.NewGuid().ToString("D") + ".json");
                File.WriteAllText(bad, "{ not json");
                T.Equal(1, SentStore.LoadDeleted("Contoso.OnMicrosoft.com", null).Count, "archive: a damaged file is skipped");

                Prefs.ReadOnly = true;
                Sent ro = Make("Read-only", 10, Meta.Publisher, true);
                Engine.Merge(ro, new List<Receipt>(), null);
                T.Check(!SentStore.SaveResults("Contoso.OnMicrosoft.com", ro), "archive: nothing is kept in a read-only run");
                Prefs.ReadOnly = false;
            }
            finally
            {
                Prefs.ReadOnly = false;
                SentStore.Root = null;
                SentStore.Enabled = false;
                try { Directory.Delete(root, true); } catch (Exception) { }
            }
        }

        static DemoTenant Demo()
        {
            DemoTenant api = new DemoTenant();
            api.Fast = true;
            return api;
        }

        static void DeleteWithDemo()
        {
            string root = TempRoot();
            SentStore.Root = root;
            SentStore.Enabled = true;
            List<Activity> logged = new List<Activity>();
            Action<Activity> h = delegate (Activity a) { logged.Add(a); };
            Engine.Logged += h;
            try
            {
                DemoTenant api = Demo();
                List<Sent> hist = api.History(null);
                T.Equal(4, hist.Count, "cleanup demo: four messages");
                List<Sent> exp = Cleanup.Expired(hist, DateTime.UtcNow);
                T.Equal(1, exp.Count, "cleanup demo: one is expired");
                string expiredId = exp[0].ScriptId;

                // Not yet due after 30 days, and Off deletes nothing.
                CleanupResult none = Engine.DeleteExpired(api, "demo", exp, 30, true, null, null);
                T.Equal(0, none.Deleted.Count, "cleanup demo: 30 days is not reached");
                none = Engine.DeleteExpired(api, "demo", exp, 0, true, null, null);
                T.Equal(0, none.Deleted.Count + none.Failed.Count, "cleanup demo: Off deletes nothing");
                T.Equal(4, api.History(null).Count, "cleanup demo: still four");
                T.Equal(0, logged.Count, "cleanup demo: nothing logged when nothing was done");

                List<string> steps = new List<string>();
                CleanupResult r = Engine.DeleteExpired(api, "demo", Cleanup.Due(hist, 7, DateTime.UtcNow), 7, true, delegate (string t) { steps.Add(t); }, null);
                T.Equal(1, r.Deleted.Count, "cleanup demo: one deleted");
                T.Equal(expiredId, r.Deleted[0], "cleanup demo: the expired one");
                T.Equal(0, r.Failed.Count, "cleanup demo: no failure");
                T.Equal(3, api.History(null).Count, "cleanup demo: gone from the tenant");
                T.Equal(1, logged.Count, "cleanup demo: one activity line for the deletion");
                T.Check(logged[0].Ok && logged[0].Action.Contains(expiredId) && logged[0].Action.Contains("Printer maintenance") && logged[0].Action.StartsWith("Automatic clean-up"), "cleanup demo: the line says what was deleted");
                T.Check(steps.Count > 0, "cleanup demo: progress is reported");
                List<Sent> kept = SentStore.LoadDeleted("demo", null);
                T.Equal(1, kept.Count, "cleanup demo: kept on this PC");
                T.Check(kept[0].ScriptId == expiredId && kept[0].Receipts.Count > 0 && kept[0].Deleted, "cleanup demo: with its results");
                T.Equal(31, kept[0].Receipts.Count, "cleanup demo: the 31 seeded devices");
                T.Equal(0, SentStore.LoadDeleted("demo", new List<string>(new string[] { expiredId })).Count, "cleanup demo: not listed when it is in the tenant");

                // By hand: deletes an expired message at once, whatever the setting.
                DemoTenant api2 = Demo();
                logged.Clear();
                SentStore.Remove("demo", expiredId);
                List<Sent> h2 = api2.History(null);
                CleanupResult r2 = Engine.DeleteExpired(api2, "demo", Cleanup.Expired(h2, DateTime.UtcNow), 0, false, null, null);
                T.Equal(1, r2.Deleted.Count, "cleanup by hand: deleted");
                T.Check(logged.Count == 1 && logged[0].Action.StartsWith("Clean-up") && !logged[0].Action.StartsWith("Automatic"), "cleanup by hand: logged as a hand clean-up");
            }
            finally
            {
                Engine.Logged -= h;
                SentStore.Root = null;
                SentStore.Enabled = false;
                try { Directory.Delete(root, true); } catch (Exception) { }
            }
        }

        // Whatever the caller passes, the engine checks again before it deletes.
        static void Safety()
        {
            string root = TempRoot();
            SentStore.Root = root;
            SentStore.Enabled = true;
            try
            {
                DemoTenant api = Demo();
                List<Sent> hist = api.History(null);
                Sent live = null;
                foreach (Sent s in hist) if (s.Message.ExpiresUtc > DateTime.UtcNow) live = s;
                Sent foreign = Make("Foreign", 40, "Contoso", true);
                foreign.ScriptId = hist[0].ScriptId;
                Sent nodata = Make(Meta.Prefix + "No data", 40, Meta.Publisher, false);
                nodata.ScriptId = hist[1].ScriptId;
                CleanupResult r = Engine.DeleteExpired(api, "demo", new List<Sent> { live, foreign, nodata, null }, 1, true, null, null);
                T.Equal(0, r.Deleted.Count + r.Failed.Count, "cleanup safety: a live, foreign, unknown or null message is skipped");
                r = Engine.DeleteExpired(api, "demo", new List<Sent> { live, foreign, nodata }, 0, false, null, null);
                T.Equal(0, r.Deleted.Count + r.Failed.Count, "cleanup safety: also by hand");
                T.Equal(4, api.History(null).Count, "cleanup safety: nothing was deleted");

                // Nothing is deleted when the results cannot be kept.
                SentStore.Enabled = false;
                List<Sent> exp = Cleanup.Expired(api.History(null), DateTime.UtcNow);
                r = Engine.DeleteExpired(api, "demo", exp, 0, false, null, null);
                T.Equal(0, r.Deleted.Count, "cleanup safety: no copy on this PC, no deletion");
                T.Equal(1, r.Failed.Count, "cleanup safety: reported as kept");
                T.Equal(4, api.History(null).Count, "cleanup safety: still in the tenant");
                SentStore.Enabled = true;

                // Nothing is deleted in a read-only run (--shot).
                Prefs.ReadOnly = true;
                r = Engine.DeleteExpired(api, "demo", exp, 0, false, null, null);
                Prefs.ReadOnly = false;
                T.Equal(0, r.Deleted.Count, "cleanup safety: nothing is deleted in a read-only run");
                T.Equal(4, api.History(null).Count, "cleanup safety: still four");

                // A failed delete keeps the message and does not mark the copy.
                FailingDelete bad = new FailingDelete(api);
                r = Engine.DeleteExpired(bad, "demo", exp, 0, false, null, null);
                T.Equal(0, r.Deleted.Count, "cleanup safety: a failed delete is not counted");
                T.Equal(1, r.Failed.Count, "cleanup safety: the failure is reported");
                T.Equal(0, SentStore.LoadDeleted("demo", null).Count, "cleanup safety: a failed delete does not hide the message");

                // A cancel stops before the next message.
                System.Threading.ManualResetEvent stop = new System.Threading.ManualResetEvent(true);
                r = Engine.DeleteExpired(api, "demo", exp, 0, false, null, stop);
                T.Equal(0, r.Deleted.Count, "cleanup safety: cancelled before the first");
            }
            finally
            {
                Prefs.ReadOnly = false;
                SentStore.Root = null;
                SentStore.Enabled = false;
                try { Directory.Delete(root, true); } catch (Exception) { }
            }
        }

        // Delete on one message keeps the results on this PC and leaves the message in the list, greyed.
        static void DeleteOne()
        {
            string root = TempRoot();
            SentStore.Root = root;
            SentStore.Enabled = true;
            List<Activity> logged = new List<Activity>();
            Action<Activity> h = delegate (Activity a) { logged.Add(a); };
            Engine.Logged += h;
            try
            {
                DemoTenant api = Demo();
                Sent live = null;
                foreach (Sent s in api.History(null)) if (s.Message.ExpiresUtc > DateTime.UtcNow) live = s;
                string id = live.ScriptId;
                bool marked = Engine.Delete(api, "demo", live);
                T.Check(marked, "delete one: the copy is marked");
                T.Equal(3, api.History(null).Count, "delete one: gone from the tenant");
                List<Sent> kept = SentStore.LoadDeleted("demo", null);
                T.Equal(1, kept.Count, "delete one: kept on this PC");
                T.Check(kept[0].ScriptId == id && kept[0].Deleted && kept[0].Receipts.Count > 0, "delete one: with its results");
                T.Check(logged.Count == 1 && logged[0].Ok && logged[0].Action.Contains(id) && logged[0].Result.Contains("kept on this PC"), "delete one: one activity line");

                // Nothing is deleted when the results cannot be kept.
                DemoTenant api2 = Demo();
                Sent other = api2.History(null)[0];
                SentStore.Enabled = false;
                bool threw = false;
                try { Engine.Delete(api2, "demo", other); }
                catch (InvalidOperationException) { threw = true; }
                SentStore.Enabled = true;
                T.Check(threw, "delete one: no copy on this PC, no deletion");
                T.Equal(4, api2.History(null).Count, "delete one: still in the tenant");

                // A failed delete does not hide the message.
                FailingDelete bad = new FailingDelete(api2);
                threw = false;
                try { Engine.Delete(bad, "demo", other); }
                catch (GraphException) { threw = true; }
                T.Check(threw, "delete one: the failure is thrown");
                T.Equal(1, SentStore.LoadDeleted("demo", null).Count, "delete one: a failed delete does not mark the copy");
            }
            finally
            {
                Engine.Logged -= h;
                SentStore.Root = null;
                SentStore.Enabled = false;
                try { Directory.Delete(root, true); } catch (Exception) { }
            }
        }

        // The made-up tenant writes nothing to this PC and nothing to the activity log.
        static void DemoKeepsNothing()
        {
            string root = TempRoot();
            SentStore.Root = root;
            SentStore.Enabled = true;
            List<Activity> logged = new List<Activity>();
            Action<Activity> h = delegate (Activity a) { logged.Add(a); };
            Engine.Logged += h;
            try
            {
                DemoTenant api = Demo();
                List<Sent> exp = Cleanup.Expired(api.History(null), DateTime.UtcNow);
                CleanupResult r = Engine.DeleteExpired(api, "contoso.onmicrosoft.com", exp, 0, false, null, null, true);
                T.Equal(1, r.Deleted.Count, "demo cleanup: deleted in memory");
                T.Check(exp[0].Deleted && exp[0].Receipts.Count > 0, "demo cleanup: marked deleted, with its results, in memory");
                T.Equal(0, logged.Count, "demo cleanup: nothing in the activity log");
                T.Equal(0, SentStore.LoadDeleted("contoso.onmicrosoft.com", null).Count, "demo cleanup: nothing kept on disk");
                T.Check(!Directory.Exists(SentStore.Folder("contoso.onmicrosoft.com")) || Directory.GetFiles(SentStore.Folder("contoso.onmicrosoft.com")).Length == 0, "demo cleanup: no file written");

                Sent live = null;
                foreach (Sent s in api.History(null)) if (s.Message.ExpiresUtc > DateTime.UtcNow) live = s;
                Engine.ReadReceipts(api, "contoso.onmicrosoft.com", live, null, true);
                T.Check(live.ReceiptsRead && SentStore.Load("contoso.onmicrosoft.com", live.ScriptId) == null, "demo: reading results writes nothing");
                Engine.Delete(api, "contoso.onmicrosoft.com", live, true);
                T.Equal(0, logged.Count, "demo delete: nothing in the activity log");
                T.Equal(2, api.History(null).Count, "demo delete: gone from the made-up tenant");
            }
            finally
            {
                Engine.Logged -= h;
                SentStore.Root = null;
                SentStore.Enabled = false;
                try { Directory.Delete(root, true); } catch (Exception) { }
            }
        }

        sealed class FailingDelete : ITenantApi
        {
            readonly ITenantApi inner;
            public FailingDelete(ITenantApi api) { inner = api; }
            public string Label { get { return inner.Label; } }
            public string Account { get { return inner.Account; } }
            public List<Device> Devices(System.Threading.WaitHandle cancel) { return inner.Devices(cancel); }
            public List<Group> Groups(string search) { return inner.Groups(search); }
            public List<Device> Members(List<Group> groups, List<Device> all, System.Threading.WaitHandle cancel) { return inner.Members(groups, all, cancel); }
            public string Create(string displayName, string description, string detectionScript) { return inner.Create(displayName, description, detectionScript); }
            public void Assign(string scriptId, Target target, DateTime startUtc) { inner.Assign(scriptId, target, startUtc); }
            public Dictionary<string, string> Push(string scriptId, List<Device> devices, Action<int, int> progress, System.Threading.WaitHandle cancel) { return inner.Push(scriptId, devices, progress, cancel); }
            public List<Sent> History(System.Threading.WaitHandle cancel) { return inner.History(cancel); }
            public List<Receipt> RunStates(string scriptId, System.Threading.WaitHandle cancel) { return inner.RunStates(scriptId, cancel); }
            public void Replace(string scriptId, string detectionScript) { inner.Replace(scriptId, detectionScript); }
            public void Delete(string scriptId) { throw new GraphException("Forbidden: you cannot delete this remediation.", 403); }
        }

        static void PolicyText()
        {
            MemoryRegistry reg = new MemoryRegistry();
            T.Equal(0, NotifyPolicy.Describe(reg).Count, "cleanup policy: nothing to describe when not set");
            reg.Set(NotifyPolicy.Key, "CleanupDays", "14");
            List<string> l = NotifyPolicy.Describe(reg);
            T.Check(l.Count == 1 && l[0] == "Expired messages are cleaned up 14 days after they expire.", "cleanup policy: described");
            reg.Set(NotifyPolicy.Key, "CleanupDays", "0");
            l = NotifyPolicy.Describe(reg);
            T.Check(l.Count == 1 && l[0] == "The automatic clean-up of expired messages is off.", "cleanup policy: off is described");
            T.Equal("CleanupDays", NotifyPolicy.CleanupDays, "cleanup policy: the value name");

            // The ADMX and ADML name the same value.
            string dir = Directory.Exists("policy") ? "policy" : Path.Combine("..", "policy");
            string admx = File.ReadAllText(Path.Combine(dir, "NotifyVice.admx"));
            string adml = File.ReadAllText(Path.Combine(dir, Path.Combine("en-US", "NotifyVice.adml")));
            T.Check(admx.Contains("valueName=\"CleanupDays\"") && admx.Contains("SUPPORTED_NotifyVice_3_1") && admx.Contains("revision=\"1.1\""), "cleanup policy: in the ADMX");
            T.Check(adml.Contains("id=\"CleanupDays\"") && adml.Contains("id=\"CleanupDays_Help\"") && adml.Contains("id=\"SUPPORTED_NotifyVice_3_1\"") && adml.Contains("presentation id=\"CleanupDays\""), "cleanup policy: in the ADML");
        }
    }
}
