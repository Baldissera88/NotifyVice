namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Drawing;
    using System.IO;
    using System.Text;
    using System.Threading;
    using System.Windows.Forms;

    // Signs in to Microsoft Graph with a device code. The tokens stay in memory until NotifyVice closes.
    public sealed class SignInDialog : PageForm
    {
        public GraphTenant Api;
        readonly GraphSession session;
        readonly Tenant tenant;
        readonly ManualResetEvent cancel = new ManualResetEvent(false);
        readonly SettingRow codeRow;
        readonly SettingRow statusRow;
        readonly FlatButton bOpen;
        DeviceCode code;

        public SignInDialog(Theme t, Tenant tn) : base("Sign in to " + tn.Label, t)
        {
            tenant = tn;
            session = new GraphSession(tn.Id, tn.ClientId);
            Size = new Size(Dpi.S(700), Dpi.S(600));
            bOpen = SmallButton("Copy code and open the sign-in page", delegate { OpenPage(); });
            bOpen.Enabled = false;
            codeRow = new SettingRow(Glyphs.Shield, "Getting a sign-in code…", "", new ButtonStrip(bOpen));
            statusRow = new SettingRow(Glyphs2.Clock, "Status", "Waiting for the sign-in service.", null);
            Add(new SectionTitle("Sign in"));
            Add(codeRow);
            Add(statusRow);
            Add(new SectionTitle("About"));
            Add(new SettingRow(Glyphs3.Lock, "Permissions",
                "NotifyVice signs in with the Microsoft Graph Command Line Tools app, or the client ID set for the tenant, and asks for these delegated permissions: " + string.Join(", ", GraphSession.Permissions) +
                ". The account also needs an Intune role that can create and assign remediations and run them on devices, such as Intune Administrator or a custom role with Device configurations and Remote tasks: Run remediation.", null));
            Add(new SettingRow(Glyphs.Info, "Nothing is saved", "The sign-in is kept in memory until NotifyVice closes. Sign in again next time.", null));
            FormClosed += delegate { cancel.Set(); };
            Shown += delegate { Start(); };
        }

        void Start()
        {
            Thread th = new Thread(delegate ()
            {
                try
                {
                    DeviceCode d = session.Start();
                    Ui(delegate
                    {
                        code = d;
                        codeRow.Title = "Code: " + d.UserCode;
                        codeRow.Desc = "Open " + d.VerificationUri + ", enter the code and sign in with an Intune administrator of " + tenant.Label + ". The code works for " + (d.ExpiresIn / 60) + " minutes.";
                        bOpen.Enabled = true;
                        Say("Waiting for you to sign in…");
                    });
                    session.Wait(d, cancel);
                    Ui(delegate { Say("Signed in as " + session.Account + ". Reading the tenant…"); });
                    GraphTenant api = new GraphTenant(session, tenant.Label);
                    api.ReadOrganization();
                    Ui(delegate
                    {
                        Api = api;
                        DialogResult = DialogResult.OK;
                        Close();
                    });
                }
                catch (OperationCanceledException) { }
                catch (Exception ex)
                {
                    Ui(delegate { Say(ex.Message); });
                }
            });
            th.IsBackground = true;
            th.Start();
        }

        void Say(string text)
        {
            statusRow.Desc = text;
            Relayout();
        }

        void Ui(MethodInvoker a)
        {
            try
            {
                if (IsDisposed || cancel.WaitOne(0)) return;
                BeginInvoke((MethodInvoker)delegate
                {
                    try { a(); }
                    catch (Exception ex) { Safe.Report(ex); }
                });
            }
            catch (Exception) { }
        }

        void OpenPage()
        {
            if (code == null) return;
            try { Clipboard.SetText(code.UserCode); } catch (Exception) { }
            string url = code.VerificationUri.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? code.VerificationUri : "https://microsoft.com/devicelogin";
            MainForm.OpenUrl(url);
        }
    }

    // Adds, changes and removes tenants.
    public sealed class TenantsDialog : PageForm
    {
        readonly List<Tenant> list;
        public bool Changed;

        public TenantsDialog(Theme t) : base("Tenants", t)
        {
            list = Tenant.Load();
            Size = new Size(Dpi.S(760), Dpi.S(620));
            FlatButton bAdd = new FlatButton("Add tenant", Glyphs3.Add);
            bAdd.Dock = DockStyle.Left;
            bAdd.ApplyTheme(t);
            bAdd.Click += Safe.Wrap(delegate { Edit(null); });
            footer.Controls.Add(bAdd);
            Fill();
        }

        void Fill()
        {
            Clear();
            Add(new SectionTitle("Tenants"));
            if (list.Count == 0) Add(new SettingRow(Glyphs3.Org, "No tenants yet", "Add a tenant with its tenant ID or a domain such as contoso.onmicrosoft.com. You sign in to each tenant when you use it.", null));
            foreach (Tenant tn in list)
            {
                Tenant x = tn;
                FlatButton bEdit = SmallButton("Change", delegate { Edit(x); });
                FlatButton bRemove = SmallButton("Remove", delegate
                {
                    if (MessageBox.Show(this, "Remove " + x.Label + " from NotifyVice?\n\nNothing is changed in the tenant. Messages that were sent stay in Intune.", "NotifyVice", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
                    list.Remove(x);
                    Save();
                });
                Add(new SettingRow(Glyphs3.Org, x.Label, x.Id + (x.Sender.Length > 0 ? "  ·  sender " + x.Sender : "") + (x.ClientId.Length > 0 ? "  ·  client ID " + x.ClientId : ""), new ButtonStrip(bEdit, bRemove)));
            }
            Add(new SectionTitle("About"));
            Add(new SettingRow(Glyphs.Info, "Several tenants", "Each tenant has its own sign-in and its own sent messages. Switch tenant with the tenant button at the top. Tenants are stored for this user in " + Prefs.Location + ".", null));
            if (IsHandleCreated) Relayout();
        }

        void Save()
        {
            Tenant.Save(list);
            Changed = true;
            Fill();
        }

        void Edit(Tenant existing)
        {
            using (TenantDialog d = new TenantDialog(theme, existing))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                if (existing == null)
                {
                    foreach (Tenant x in list)
                    {
                        if (x.Key == d.Result.Key)
                        {
                            MessageBox.Show(this, x.Label + " is already in the list.", "NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return;
                        }
                    }
                    list.Add(d.Result);
                }
                else
                {
                    existing.Name = d.Result.Name;
                    existing.Id = d.Result.Id;
                    existing.Sender = d.Result.Sender;
                    existing.ClientId = d.Result.ClientId;
                }
                Save();
            }
        }
    }

    public sealed class TenantDialog : PageForm
    {
        public Tenant Result;
        readonly TextBox name = Box(), id = Box(), sender = Box(), client = Box();
        readonly FlatButton bSave = new FlatButton("Save", null);

        public TenantDialog(Theme t, Tenant existing) : base(existing == null ? "Add tenant" : "Change " + existing.Label, t)
        {
            Size = new Size(Dpi.S(700), Dpi.S(560));
            if (existing != null)
            {
                name.Text = existing.Name;
                id.Text = existing.Id;
                sender.Text = existing.Sender;
                client.Text = existing.ClientId;
            }
            Add(new SectionTitle("Tenant"));
            Add(Row(Glyphs3.Edit, "Name", "What NotifyVice shows, such as the customer name.", name));
            Add(Row(Glyphs3.Org, "Tenant ID or domain", "The directory (tenant) ID, or a domain of the tenant such as contoso.onmicrosoft.com.", id));
            Add(Row(Glyphs3.Bell, "Sender", "Shown on every message, such as Contoso IT. Can be changed per message.", sender));
            Add(new SectionTitle("Sign-in app"));
            Add(Row(Glyphs3.Lock, "Client ID", "Leave empty to sign in with Microsoft Graph Command Line Tools. Set your own app registration (public client, with the delegated permissions) when that app is blocked in the tenant.", client));
            name.HandleCreated += delegate { MainForm.Cue(name, "Contoso"); };
            id.HandleCreated += delegate { MainForm.Cue(id, "contoso.onmicrosoft.com"); };
            sender.HandleCreated += delegate { MainForm.Cue(sender, "Contoso IT"); };
            client.HandleCreated += delegate { MainForm.Cue(client, GraphSession.DefaultClientId); };

            bClose.Text = "Cancel";
            bClose.Primary = false;
            bClose.ApplyTheme(t);
            bSave.Primary = true;
            bSave.Dock = DockStyle.Right;
            bSave.Width = Math.Max(bSave.Width, Dpi.S(96));
            bSave.ApplyTheme(t);
            bSave.Click += Safe.Wrap(delegate { Save(); });
            Panel gap = new Panel();
            gap.Dock = DockStyle.Right;
            gap.Width = Dpi.S(8);
            footer.Controls.Add(gap);
            footer.Controls.Add(bSave);
            footer.Controls.SetChildIndex(bSave, 0);
            footer.Controls.SetChildIndex(gap, 1);
        }

        static TextBox Box()
        {
            TextBox b = new TextBox();
            b.Width = Dpi.S(280);
            b.Font = Fonts.Ui;
            b.BorderStyle = BorderStyle.FixedSingle;
            return b;
        }

        SettingRow Row(string glyph, string title, string desc, TextBox box)
        {
            box.BackColor = theme.Field;
            box.ForeColor = theme.Text;
            return new SettingRow(glyph, title, desc, box);
        }

        void Save()
        {
            string tid = id.Text.Trim();
            if (!Tenant.IsValidId(tid))
            {
                MessageBox.Show(this, "Enter a tenant ID, such as 72f988bf-86f1-41af-91ab-2d7cd011db47, or a domain such as contoso.onmicrosoft.com.", "NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                id.Focus();
                return;
            }
            Guid g;
            string cid = client.Text.Trim();
            if (cid.Length > 0 && !Guid.TryParse(cid, out g))
            {
                MessageBox.Show(this, "The client ID must be a GUID, or empty.", "NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                client.Focus();
                return;
            }
            Result = new Tenant();
            Result.Name = name.Text.Trim();
            Result.Id = tid;
            Result.Sender = sender.Text.Trim();
            Result.ClientId = cid;
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    // Picks Entra groups to send a message to.
    public sealed class GroupDialog : Form
    {
        public readonly List<Group> Chosen = new List<Group>();
        readonly ITenantApi api;
        readonly Theme theme;
        readonly TextBox search = new TextBox();
        readonly Table<Group> table = new Table<Group>();
        readonly Label note = new Label();
        readonly FlatButton bOk = new FlatButton("Use selected groups", null);
        readonly FlatButton bCancel = new FlatButton("Cancel", null);
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        int generation;

        public GroupDialog(Theme t, ITenantApi tenant, List<Group> current)
        {
            api = tenant;
            theme = t;
            Text = "Choose groups";
            Font = Fonts.Ui;
            Icon = Program.AppIcon();
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            Size = new Size(Dpi.S(720), Dpi.S(560));
            BackColor = t.Bg;
            ForeColor = t.Text;
            Padding = new Padding(Dpi.S(16));

            Panel top = new Panel();
            top.Dock = DockStyle.Top;
            top.Height = Dpi.S(40);
            search.Dock = DockStyle.Fill;
            search.BorderStyle = BorderStyle.FixedSingle;
            search.BackColor = t.Field;
            search.ForeColor = t.Text;
            search.HandleCreated += delegate { MainForm.Cue(search, "Search groups by name"); };
            top.Controls.Add(search);

            table.Col("Group", 260, delegate (Group g) { return g.Name; }).Fill = true;
            table.Col("Type", 90, delegate (Group g) { return g.Dynamic ? "Dynamic" : "Assigned"; });
            table.Col("Description", 240, delegate (Group g) { return g.Description; }).Fill = true;
            table.MultiSelect = true;
            table.EmptyText = "Searching…";
            table.ApplyTheme(t);
            Panel card = new Panel();
            card.Dock = DockStyle.Fill;
            card.Padding = new Padding(1);
            card.BackColor = t.Divider;
            table.Grid.Dock = DockStyle.Fill;
            card.Controls.Add(table.Grid);

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = Dpi.S(56);
            bottom.Padding = new Padding(0, Dpi.S(14), 0, 0);
            note.Dock = DockStyle.Fill;
            note.TextAlign = ContentAlignment.MiddleLeft;
            note.ForeColor = t.Text3;
            note.Text = "Select one or more groups. Device groups and user groups both work: a user group reaches the users' Windows devices.";
            bOk.Primary = true;
            bOk.Dock = DockStyle.Right;
            bOk.AutoWidth();
            bOk.ApplyTheme(t);
            bOk.Click += Safe.Wrap(delegate { Accept(); });
            bCancel.Dock = DockStyle.Right;
            bCancel.Width = Dpi.S(96);
            bCancel.ApplyTheme(t);
            bCancel.Click += delegate { Close(); };
            Panel gap = new Panel();
            gap.Dock = DockStyle.Right;
            gap.Width = Dpi.S(8);
            bottom.Controls.Add(note);
            bottom.Controls.Add(bCancel);
            bottom.Controls.Add(gap);
            bottom.Controls.Add(bOk);

            Panel spacer = new Panel();
            spacer.Dock = DockStyle.Top;
            spacer.Height = Dpi.S(10);
            Controls.Add(card);
            Controls.Add(spacer);
            Controls.Add(top);
            Controls.Add(bottom);

            timer.Interval = 350;
            timer.Tick += Safe.Wrap(delegate { timer.Stop(); Find(); });
            search.TextChanged += delegate { timer.Stop(); timer.Start(); };
            table.Grid.CellDoubleClick += delegate (object s, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) Safe.Run(Accept); };
            HandleCreated += delegate { Draw.TitleBar(Handle, theme); };
            Shown += delegate { search.Focus(); Find(); };
            if (current != null) Chosen.AddRange(current);
        }

        void Accept()
        {
            Chosen.Clear();
            Chosen.AddRange(table.SelectedItems);
            DialogResult = Chosen.Count > 0 ? DialogResult.OK : DialogResult.Cancel;
            Close();
        }

        void Find()
        {
            int gen = ++generation;
            string q = search.Text;
            table.EmptyText = "Searching…";
            table.SetRows(new List<Group>());
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<Group> found = null;
                string err = null;
                try { found = api.Groups(q); }
                catch (Exception ex) { err = ex.Message; }
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (gen != generation) return;
                        table.EmptyText = err != null ? "Groups could not be read: " + err : "No groups match.";
                        table.SetRows(found ?? new List<Group>());
                        foreach (Group c in Chosen) foreach (Group g in table.Rows) if (g.Id == c.Id) table.Grid.Rows[table.Rows.IndexOf(g)].Selected = true;
                    });
                }
                catch (Exception) { }
            });
        }

        protected override bool ProcessCmdKey(ref System.Windows.Forms.Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { Close(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    // Shows what will be sent, and to whom, before anything is created in Intune.
    public sealed class ConfirmDialog : PageForm
    {
        readonly FlatButton bSend = new FlatButton("Send", Glyphs3.Send);

        public ConfirmDialog(Theme t, string tenant, Message m, Target target, Delivery d, bool alsoAssign, int deviceCount) : base("Send message", t)
        {
            Size = new Size(Dpi.S(720), Dpi.S(640));
            Add(new SectionTitle("Message"));
            Add(new SettingRow(SeverityGlyph(m.Severity), m.Title, Txt.Short(m.Body, 400), null));
            SettingRow how = new SettingRow(m.Display == Display.Window ? Glyphs3.Window : Glyphs3.Bell,
                m.Display == Display.Window ? "Window that must be confirmed" : "Notification",
                (m.Display == Display.Window ? "Stays on top until the user presses OK, for up to " + m.WaitMinutes + " minutes. " : "") +
                "From " + (m.Sender.Trim().Length > 0 ? m.Sender.Trim() : "IT") + ". Shown until " + Txt.LocalShort(m.ExpiresUtc) + ".", null);
            Add(how);

            Add(new SectionTitle("To"));
            string who = target.Describe() + " in " + tenant;
            string when;
            if (d == Delivery.NextCheckIn) when = "Assigned to run once. Devices show it when they next check in for remediations, which can take up to about 8 hours, and while it has not expired.";
            else
            {
                when = (deviceCount >= 0 ? Txt.Plural(deviceCount, "device gets", "devices get") + " it now" : "The devices get it now") + ", like Run remediation on each device. A device that is on and online shows it within minutes.";
                if (alsoAssign && target.Kind != TargetKind.Devices) when += " It is also assigned, so devices that are off show it when they check in.";
            }
            Add(new SettingRow(target.Kind == TargetKind.Devices ? Glyphs2.Device : target.Kind == TargetKind.Groups ? Glyphs3.People : Glyphs3.Globe, who, when, null));

            Add(new SectionTitle("What NotifyVice creates"));
            Add(new SettingRow(Glyphs.Shield, "A remediation in Intune",
                "Named \"" + Meta.DisplayName(m) + "\". It runs as the signed-in user, shows the message once per user, and reports the result. Remediations need Windows Enterprise or Education E3 or E5, or an equal license, on the devices. Delete it on the Sent tab when it is no longer needed.", null));

            bClose.Text = "Cancel";
            bClose.Primary = false;
            bClose.ApplyTheme(t);
            bSend.Primary = true;
            bSend.Dock = DockStyle.Right;
            bSend.AutoWidth();
            bSend.Width = Math.Max(bSend.Width, Dpi.S(120));
            bSend.ApplyTheme(t);
            bSend.Click += Safe.Wrap(delegate
            {
                DialogResult = DialogResult.OK;
                Close();
            });
            Panel gap = new Panel();
            gap.Dock = DockStyle.Right;
            gap.Width = Dpi.S(8);
            footer.Controls.Add(gap);
            footer.Controls.Add(bSend);
            footer.Controls.SetChildIndex(bSend, 0);
            footer.Controls.SetChildIndex(gap, 1);
        }

        public static string SeverityGlyph(Severity s)
        {
            return s == Severity.Information ? Glyphs.Info : Glyphs3.Warning;
        }
    }

    public sealed class AboutDialog : PageForm
    {
        public AboutDialog(Theme t) : base("About NotifyVice", t)
        {
            AboutHero hero = new AboutHero();
            hero.Version = "Version " + Cli.Version;
            hero.Detail = "Built " + Program.BuildDate;
            hero.Developer = Program.Developer;
            hero.Blurb = "Sends messages to Windows devices in Intune: to all devices, to groups or to single devices, in one or more tenants. Shows which devices showed the message and which users confirmed it. A companion to LogVice, PolicyVice and TrackVice.";
            hero.License = "Free to use under the Vice Tools License.";
            Add(hero);
            Add(new SectionTitle("How it works"));
            Add(new SettingRow(Glyphs.Shield, "A remediation per message",
                "Each message is a remediation in Intune that runs as the signed-in user. Its detection script shows the message once per user and writes one line with the result, which NotifyVice reads back. " +
                "Send now runs it on each device like Run remediation. Send at next check-in assigns it to run once.", null));
            Add(new SettingRow(Glyphs3.Lock, "Permissions", "Delegated Microsoft Graph permissions: " + string.Join(", ", GraphSession.Permissions) + ". An Intune role that can create and assign remediations and run them on devices.", null));
            Add(new SettingRow(Glyphs3.Warning, "Licenses", "Remediations need Windows Enterprise or Education E3 or E5, Microsoft 365 F3, or Windows 365 Enterprise on the devices. Messages reach only Windows devices that Intune manages.", null));
            Add(new SectionTitle("Command line"));
            KeyTable cli = new KeyTable(true, Cli.Help);
            Add(cli);
            Add(new SectionTitle("Keyboard shortcuts"));
            Add(new KeyTable(false,
                new string[] { "Ctrl+Enter", "Send the message" },
                new string[] { "Ctrl+Shift+Enter", "Test the message on this PC" },
                new string[] { "F5", "Read devices and sent messages again" },
                new string[] { "Ctrl+F", "Search devices" },
                new string[] { "Ctrl+T", "Switch tenant" },
                new string[] { "Ctrl+,", "Settings" },
                new string[] { "F1", "This page" },
                new string[] { "Esc", "Clear the search, or close this page" }));

            FlatButton bCopy = new FlatButton("Copy details", Glyphs.Copy);
            bCopy.Dock = DockStyle.Left;
            bCopy.ApplyTheme(t);
            bCopy.Click += Safe.Wrap(delegate
            {
                StringBuilder b = new StringBuilder();
                b.Append("NotifyVice ").Append(Cli.Version).Append(" (built ").Append(Program.BuildDate).Append(") by ").Append(Program.Developer).Append("\r\n");
                b.Append("Windows: ").Append(Program.OsVersion()).Append("\r\n");
                b.Append(".NET: ").Append(Environment.Version).Append(Environment.Is64BitProcess ? ", 64-bit" : ", 32-bit").Append("\r\n");
                b.Append("User: ").Append(Cli.UserName).Append("\r\n");
                b.Append("Program: ").Append(Program.Location).Append("\r\n\r\n").Append(cli.AsText());
                bCopy.Text = Menus.Copy(b.ToString()) ? "Copied" : "Clipboard busy";
            });
            footer.Controls.Add(bCopy);
        }
    }

    public sealed class SettingsDialog : PageForm
    {
        public event EventHandler ThemeChanged;
        readonly SettingRow logViceRow;

        public SettingsDialog(Theme t) : base("NotifyVice settings", t)
        {
            string[] themes = { "System", "Light", "Dark", "Vice" };
            Segmented segTheme = new Segmented(themes);
            int ti = Array.IndexOf(themes, Prefs.Get("Theme", "System"));
            segTheme.Selected = ti < 0 ? 0 : ti;
            segTheme.Changed += Safe.Wrap(delegate
            {
                Prefs.Set("Theme", themes[segTheme.Selected]);
                Retheme(Theme.Named(themes[segTheme.Selected]));
                if (ThemeChanged != null) ThemeChanged(this, EventArgs.Empty);
            });
            Add(new SectionTitle("Appearance"));
            Add(new SettingRow(Glyphs2.Palette, "Theme", "Light, Dark or Vice, or follow the Windows app mode. The same themes as LogVice and PolicyVice.", segTheme));

            Segmented hours = new Segmented("4 h", "1 day", "3 days", "1 week");
            int[] hourValues = { 4, 24, 72, 168 };
            int hi = Array.IndexOf(hourValues, Prefs.GetInt("ExpiryHours", 24));
            hours.Selected = hi < 0 ? 1 : hi;
            hours.Changed += Safe.Wrap(delegate { Prefs.Set("ExpiryHours", Cli.Num(hourValues[hours.Selected])); });
            Toggle assign = new Toggle();
            assign.On = Prefs.GetBool("AlsoAssign", true);
            assign.Changed += Safe.Wrap(delegate { Prefs.SetBool("AlsoAssign", assign.On); });
            Add(new SectionTitle("New messages"));
            Add(new SettingRow(Glyphs2.Clock, "Show for", "How long a new message is shown by default. Devices that get it later do not show it.", hours));
            Add(new SettingRow(Glyphs3.Globe, "Also reach devices that are off", "When a message to groups or all devices is sent now, also assign it to run once, so devices that are off show it when they check in.", assign));

            FlatButton bBrowse = SmallButton("Browse", delegate { Browse(); });
            FlatButton bClear = SmallButton("Clear", delegate
            {
                Prefs.Set("LogVicePath", null);
                UpdateLogVice();
            });
            logViceRow = new SettingRow(Glyphs2.Folder, "LogVice", "", new ButtonStrip(bBrowse, bClear));
            Add(new SectionTitle("LogVice"));
            Add(logViceRow);
            UpdateLogVice();

            FlatButton bBrandFolder = SmallButton("Browse", delegate
            {
                using (FolderBrowserDialog d = new FolderBrowserDialog())
                {
                    d.Description = "Choose the folder with the team's brands, such as a synced Teams or OneDrive folder.";
                    d.SelectedPath = Brand.Root;
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    Prefs.Set("BrandFolder", d.SelectedPath);
                }
                UpdateBrandFolder();
            });
            FlatButton bBrandReset = SmallButton("Reset", delegate
            {
                Prefs.Set("BrandFolder", null);
                UpdateBrandFolder();
            });
            brandRow = new SettingRow(Glyphs2.Folder, "Brand folder", "", new ButtonStrip(bBrandFolder, bBrandReset));
            brandRow.MonoDesc = true;
            Add(new SectionTitle("Branding"));
            Add(brandRow);
            UpdateBrandFolder();

            Add(new SectionTitle("Data"));
            SettingRow store = new SettingRow(Glyphs2.Settings, "Where settings and tenants are stored", Prefs.Location, null);
            store.MonoDesc = true;
            Add(store);
            FlatButton bFolder = SmallButton("Open folder", delegate { MainForm.OpenPath(ActivityLog.Folder); });
            SettingRow log = new SettingRow(Glyphs3.History, "Activity log", ActivityLog.FilePath + "\nEverything NotifyVice creates, sends and deletes, with who did it, in the CMTrace format. A copy of each sent message and its devices is kept in the Sent folder next to it.", new ButtonStrip(bFolder));
            log.MonoDesc = true;
            Add(log);
        }

        readonly SettingRow brandRow;

        void UpdateBrandFolder()
        {
            brandRow.Desc = Brand.Root + "\nWhere brands are kept. Choose a synced Teams or OneDrive folder to share the brands with the team.";
            if (IsHandleCreated) Relayout();
        }

        void UpdateLogVice()
        {
            string custom = Prefs.Get("LogVicePath", null);
            string found = LogViceLink.Find();
            if (!string.IsNullOrEmpty(custom)) logViceRow.Desc = "Chosen: " + custom + (found == custom ? "" : " (not found)");
            else if (found != null) logViceRow.Desc = "Found: " + found;
            else logViceRow.Desc = "Not found. NotifyVice looks for the LogVice MSI install, App Paths and LogVice.exe next to NotifyVice.exe. Browse to choose it.";
            if (IsHandleCreated) Relayout();
        }

        void Browse()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = "LogVice|LogVice.exe|Programs|*.exe";
                d.Title = "Locate LogVice";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                Prefs.Set("LogVicePath", d.FileName);
            }
            UpdateLogVice();
        }
    }
}
