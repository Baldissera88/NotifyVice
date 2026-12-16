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

    // Signs in to Microsoft Graph, by default through the browser, or with a code. The tokens stay in memory until NotifyVice closes.
    public sealed class SignInDialog : PageForm
    {
        const int BrowserTimeoutSeconds = 180;

        public GraphTenant Api;
        // How the sign-in ended: "browser", "code" (chosen), or "fallback" (the browser could not be used, so the code was). Null until it ends.
        public string MethodUsed;
        // The session that was signed in, for a caller that needs the account and tenant ID.
        public GraphSession Session;
        // A user name for the Microsoft sign-in page, or null. SelectAccount asks which account to use instead.
        public string LoginHint;
        public bool SelectAccount;
        readonly Tenant tenant;
        // Browser or DeviceCode when the policy fixes the method, or null.
        readonly string forced;
        readonly SettingRow codeRow;
        readonly SettingRow statusRow;
        readonly FlatButton bOpen;
        readonly FlatButton bSwitch;
        readonly ButtonStrip strip;
        ManualResetEvent run;
        int gen;
        bool browserMode;
        bool fellBack;
        string browserUrl;
        DeviceCode code;
        string note;

        public SignInDialog(Theme t, Tenant tn) : base("Sign in to " + tn.Label, t)
        {
            tenant = tn;
            forced = SignInMethods.Normalize(NotifyPolicy.Text(NotifyPolicy.Live, NotifyPolicy.SignInMethod));
            Size = new Size(Dpi.S(700), Dpi.S(640));
            bOpen = SmallButton("Open the browser again", delegate { OpenAgain(); });
            bSwitch = SmallButton("Sign in with a code instead", delegate { SwitchMethod(); });
            bOpen.Enabled = false;
            strip = new ButtonStrip(bOpen, bSwitch);
            codeRow = new SettingRow(Glyphs.Shield, "Starting the sign-in…", "", strip);
            codeRow.WrapAccessory = true;
            statusRow = new SettingRow(Glyphs2.Clock, "Status", "Waiting for the sign-in service.", null);
            Add(new SectionTitle("Sign in"));
            Add(codeRow);
            Add(statusRow);
            Add(new SectionTitle("About"));
            Add(new SettingRow(Glyphs3.Lock, "Permissions",
                "NotifyVice signs in with the Microsoft Graph Command Line Tools app, or the client ID set for the tenant, and asks for these delegated permissions: " + string.Join(", ", GraphSession.Permissions) +
                ". The account also needs an Intune role that can create and assign remediations and run them on devices, such as Intune Administrator or a custom role with Device configurations and Remote tasks: Run remediation.", null));
            Add(new SettingRow(Glyphs.Info, "Browser or code",
                "With the browser, NotifyVice opens the Microsoft sign-in page and your browser comes back to this PC on http://localhost. On a PC joined to Entra ID it often signs you in by itself. " +
                "With a code, you type a code on a web page instead. Your own app registration needs the redirect address http://localhost under Mobile and desktop applications for the browser.", null));
            Add(new SettingRow(Glyphs.Info, "Nothing is saved", "The sign-in is kept in memory until NotifyVice closes. Sign in again next time.", null));
            FormClosed += delegate { if (run != null) run.Set(); };
            Shown += delegate
            {
                string method = SignInMethods.Resolve(forced, Prefs.Get("SignInMethod", null));
                StartRun(method == SignInMethods.Browser, null);
            };
        }

        void ShowButtons(bool open, bool swap, string swapText)
        {
            bOpen.Visible = open;
            // The DeviceCode policy takes away the switch to the browser. With the Browser policy the code stays one click away.
            bSwitch.Visible = swap && (forced == null || (forced == SignInMethods.Browser && browserMode));
            bSwitch.Text = swapText;
            bSwitch.AutoWidth();
            bSwitch.Width += Dpi.S(8);
            strip.Fit();
            Relayout();
        }

        void SwitchMethod()
        {
            fellBack = false;
            StartRun(!browserMode, null);
        }

        // Starts the sign-in again, in the browser or with a code. An earlier one that is still waiting is stopped.
        void StartRun(bool browser, string why)
        {
            if (run != null) run.Set();
            ManualResetEvent mine = new ManualResetEvent(false);
            run = mine;
            int g = ++gen;
            browserMode = browser;
            code = null;
            browserUrl = null;
            note = why;
            bOpen.Enabled = false;
            if (browser)
            {
                codeRow.Title = "Sign in with your browser";
                codeRow.Desc = "NotifyVice opens your browser. Sign in there. On a PC joined to Entra ID it often signs you in by itself.";
                bOpen.Text = "Open the browser again";
                ShowButtons(true, true, "Sign in with a code instead");
                Say("Starting…");
                StartBrowser(g, mine);
            }
            else
            {
                codeRow.Title = "Getting a sign-in code…";
                codeRow.Desc = why ?? "";
                bOpen.Text = "Copy code and open the sign-in page";
                ShowButtons(true, forced == null, "Use the browser instead");
                Say("Waiting for the sign-in service.");
                StartCode(g, mine);
            }
        }

        void StartBrowser(int g, ManualResetEvent mine)
        {
            Thread th = new Thread(delegate ()
            {
                GraphSession session = new GraphSession(tenant.Id, tenant.ClientId);
                BrowserSession s = null;
                try
                {
                    s = session.StartBrowser(LoginHint, SelectAccount);
                    try { MainForm.OpenUrlOrThrow(s.Url); }
                    catch (Exception ex)
                    {
                        s.Dispose();
                        throw new SignInFallbackException("NotifyVice could not start the browser (" + ex.Message + ").");
                    }
                    string url = s.Url;
                    Ui(g, delegate
                    {
                        browserUrl = url;
                        bOpen.Enabled = true;
                        Say("Waiting for you to sign in in the browser… It stops after " + (BrowserTimeoutSeconds / 60) + " minutes.");
                    });
                    session.WaitBrowser(s, mine, BrowserTimeoutSeconds);
                    Finish(g, session, "browser");
                }
                catch (OperationCanceledException) { }
                catch (SignInFallbackException ex)
                {
                    if (s != null) s.Dispose();
                    string m = ex.Message;
                    Ui(g, delegate
                    {
                        fellBack = true;
                        StartRun(false, m + " Signing in with a code instead.");
                    });
                }
                catch (Exception ex)
                {
                    if (s != null) s.Dispose();
                    string m = ex.Message;
                    Ui(g, delegate { Say(m); });
                }
            });
            th.IsBackground = true;
            th.Start();
        }

        void StartCode(int g, ManualResetEvent mine)
        {
            Thread th = new Thread(delegate ()
            {
                GraphSession session = new GraphSession(tenant.Id, tenant.ClientId);
                try
                {
                    DeviceCode d = session.Start();
                    Ui(g, delegate
                    {
                        code = d;
                        codeRow.Title = "Code: " + d.UserCode;
                        codeRow.Desc = (note != null ? note + " " : "") + "Open " + d.VerificationUri + ", enter the code and sign in with an Intune administrator of " + tenant.Label + ". The code works for " + (d.ExpiresIn / 60) + " minutes.";
                        bOpen.Enabled = true;
                        Say("Waiting for you to sign in…");
                    });
                    session.Wait(d, mine);
                    Finish(g, session, fellBack ? "fallback" : "code");
                }
                catch (OperationCanceledException) { }
                catch (Exception ex)
                {
                    string m = ex.Message;
                    Ui(g, delegate { Say(m); });
                }
            });
            th.IsBackground = true;
            th.Start();
        }

        // Reads the tenant with the new session, then closes with OK.
        void Finish(int g, GraphSession session, string method)
        {
            Ui(g, delegate { Say("Signed in as " + session.Account + ". Reading the tenant…"); });
            GraphTenant api = new GraphTenant(session, tenant.Label);
            api.ReadOrganization();
            Ui(g, delegate
            {
                Api = api;
                Session = session;
                MethodUsed = method;
                DialogResult = DialogResult.OK;
                Close();
            });
        }

        void Say(string text)
        {
            statusRow.Desc = text;
            Relayout();
        }

        void Ui(int g, MethodInvoker a)
        {
            try
            {
                if (IsDisposed || g != gen || (run != null && run.WaitOne(0))) return;
                BeginInvoke((MethodInvoker)delegate
                {
                    try { if (g == gen) a(); }
                    catch (Exception ex) { Safe.Report(ex); }
                });
            }
            catch (Exception) { }
        }

        void OpenAgain()
        {
            if (browserMode)
            {
                if (browserUrl != null) MainForm.OpenUrl(browserUrl);
                return;
            }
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
        // Set when a tenant was connected with the Add tenant window. The caller saves it and switches to it.
        public TenantAdded Added;

        public TenantsDialog(Theme t) : base("Tenants", t)
        {
            list = Tenant.Load();
            Size = new Size(Dpi.S(760), Dpi.S(620));
            FlatButton bAdd = new FlatButton("Add tenant", Glyphs3.Add);
            bAdd.Dock = DockStyle.Left;
            bAdd.ApplyTheme(t);
            bAdd.Click += Safe.Wrap(delegate { Connect(); });
            footer.Controls.Add(bAdd);
            Fill();
        }

        void Fill()
        {
            Clear();
            Add(new SectionTitle("Tenants"));
            if (list.Count == 0) Add(new SettingRow(Glyphs3.Org, "No tenants yet", "Select Add tenant and sign in with Microsoft. NotifyVice finds the tenant ID and the name by itself.", null));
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

        // Opens the Add tenant window. When a tenant comes back, this window closes and the main window takes over.
        void Connect()
        {
            using (AddTenantDialog d = new AddTenantDialog(theme, list))
            {
                if (d.ShowDialog(this) != DialogResult.OK || d.Added == null) return;
                Added = d.Added;
            }
            DialogResult = DialogResult.OK;
            Close();
        }

        void Edit(Tenant existing)
        {
            using (TenantDialog d = new TenantDialog(theme, existing))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                existing.Name = d.Result.Name;
                existing.Id = d.Result.Id;
                existing.Sender = d.Result.Sender;
                existing.ClientId = d.Result.ClientId;
                Save();
            }
        }
    }

    public sealed class TenantDialog : PageForm
    {
        public Tenant Result;
        readonly TextBox name = Box(), id = Box(), sender = Box(), client = Box();
        readonly FlatButton bSave = new FlatButton("Save", null);
        // The client ID of the tenant is kept as it is when the policy sets one.
        readonly string keptClient;

        public TenantDialog(Theme t, Tenant existing) : base("Change " + existing.Label, t)
        {
            Size = new Size(Dpi.S(700), Dpi.S(560));
            keptClient = existing.ClientId;
            name.Text = existing.Name;
            id.Text = existing.Id;
            sender.Text = existing.Sender;
            client.Text = existing.ClientId;
            Add(new SectionTitle("Tenant"));
            Add(Row(Glyphs3.Edit, "Name", "What NotifyVice shows, such as the customer name. For example Contoso.", name));
            Add(Row(Glyphs3.Org, "Tenant ID or domain", "The directory (tenant) ID, or a domain of the tenant. For example contoso.onmicrosoft.com.", id));
            Add(Row(Glyphs3.Bell, "Sender", "Shown on every message. For example Contoso IT. Can be changed per message.", sender));
            Add(new SectionTitle("Sign-in app"));
            Add(Row(Glyphs3.Lock, "Client ID", NotifyPolicy.ClientId(NotifyPolicy.Live) != null ? "Set by your organization." : "Optional. Leave empty to sign in with Microsoft Graph Command Line Tools. Set your own app registration (public client, with the delegated permissions) when that app is blocked in the tenant.", client));
            name.HandleCreated += delegate { MainForm.Cue(name, "for example Contoso"); };
            id.HandleCreated += delegate { MainForm.Cue(id, "for example contoso.onmicrosoft.com"); };
            sender.HandleCreated += delegate { MainForm.Cue(sender, "for example Contoso IT"); };
            client.HandleCreated += delegate { MainForm.Cue(client, "for example 11111111-2222-3333-4444-555555555555"); };
            if (NotifyPolicy.ClientId(NotifyPolicy.Live) != null)
            {
                client.Text = NotifyPolicy.ClientId(NotifyPolicy.Live);
                client.Enabled = false;
            }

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
            if (client.Enabled && cid.Length > 0 && !Guid.TryParse(cid, out g))
            {
                MessageBox.Show(this, "The client ID must be a GUID, or empty.", "NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                client.Focus();
                return;
            }
            Result = new Tenant();
            Result.Name = name.Text.Trim();
            Result.Id = tid;
            Result.Sender = sender.Text.Trim();
            Result.ClientId = client.Enabled ? cid : keptClient;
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
}
