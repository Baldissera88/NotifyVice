namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Threading;
    using System.Windows.Forms;

    // What the Add tenant window hands back: the tenant to use and the session that is already signed in.
    public sealed class TenantAdded
    {
        public Tenant Tenant;
        public GraphTenant Api;
        public string MethodUsed;
        // True when the tenant was in the list already. Tenant is then the one from the list.
        public bool Existing;
    }

    // Connects a tenant without typing: sign in with Microsoft, or find the tenant from an email address or a domain first.
    // Then the name and the sender can be changed before the tenant is added.
    public sealed class AddTenantDialog : PageForm
    {
        public TenantAdded Added;

        readonly List<Tenant> list;
        readonly TextBox address = Box(Dpi.S(260)), advId = Box(Dpi.S(280)), advClient = Box(Dpi.S(280)), name = Box(Dpi.S(280)), sender = Box(Dpi.S(280));
        readonly FlatButton bMicrosoft = new FlatButton("Sign in with Microsoft", Glyphs.Shield);
        readonly FlatButton bFind;
        readonly FlatButton bAdvanced;
        readonly FlatButton bAdd = new FlatButton("Add tenant", null);
        readonly FlatButton bManual;
        readonly SettingRow rowMicrosoft, rowFind, rowAdvanced, rowId, rowClient, rowStatus, rowSigned, rowName, rowSender, rowManual;
        readonly SectionTitle tConnect = new SectionTitle("Connect a tenant");
        readonly SectionTitle tFind = new SectionTitle("Or find the tenant by address");
        readonly SectionTitle tSigned = new SectionTitle("Signed in");
        readonly SectionTitle tDetails = new SectionTitle("Details");
        readonly bool clientLocked;
        bool advanced, found, finding;
        string statusText = "";
        // The result of the sign-in, while the details are shown.
        GraphTenant api;
        string methodUsed, tenantId, clientForTenant;

        public AddTenantDialog(Theme t, List<Tenant> existing) : base("Add tenant", t)
        {
            list = existing ?? new List<Tenant>();
            Size = new Size(Dpi.S(700), Dpi.S(620));
            clientLocked = NotifyPolicy.ClientId(NotifyPolicy.Live) != null;

            bMicrosoft.Primary = true;
            bMicrosoft.Height = Dpi.S(44);
            bMicrosoft.Width = Dpi.S(220);
            bMicrosoft.ApplyTheme(t);
            bMicrosoft.Click += Safe.Wrap(delegate { MicrosoftSignIn(); });
            rowMicrosoft = new SettingRow(Glyphs.Shield, "Sign in with Microsoft",
                "Sign in with an administrator of the tenant. NotifyVice finds the tenant ID, the name and the domain by itself, so there is nothing to type.", bMicrosoft);
            rowMicrosoft.WrapAccessory = true;

            bFind = SmallButton("Find tenant", delegate { FindTenant(); });
            bFind.Width = Math.Max(bFind.Width, Dpi.S(96));
            address.BackColor = t.Field;
            address.ForeColor = t.Text;
            address.HandleCreated += delegate { MainForm.Cue(address, "for example anna@fabrikam.com or fabrikam.com"); };
            address.KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.KeyCode != Keys.Enter) return;
                e.Handled = e.SuppressKeyPress = true;
                FindTenant();
            };
            ButtonStrip find = new ButtonStrip(address, bFind);
            find.Fit();
            rowFind = new SettingRow(Glyphs3.Org, "Email address or domain",
                "NotifyVice asks Microsoft which tenant uses it, then signs you in to that tenant. Use this when you know the address but not the tenant.", find);
            rowFind.WrapAccessory = true;

            bAdvanced = SmallButton("Advanced", delegate { advanced = !advanced; Render(); });
            rowAdvanced = new SettingRow(Glyphs3.Lock, "Advanced", "Special cases: a tenant ID or domain you already know, or your own app registration.", new ButtonStrip(bAdvanced));
            advId.BackColor = advClient.BackColor = t.Field;
            advId.ForeColor = advClient.ForeColor = t.Text;
            advId.HandleCreated += delegate { MainForm.Cue(advId, "for example contoso.onmicrosoft.com"); };
            advClient.HandleCreated += delegate { MainForm.Cue(advClient, "for example 11111111-2222-3333-4444-555555555555"); };
            rowId = new SettingRow(Glyphs3.Org, "Tenant ID or domain", "Optional. For example contoso.onmicrosoft.com. Leave empty to let the sign-in find it.", advId);
            if (clientLocked)
            {
                advClient.Text = NotifyPolicy.ClientId(NotifyPolicy.Live);
                advClient.Enabled = false;
            }
            rowClient = new SettingRow(Glyphs3.Lock, "Client ID",
                clientLocked ? "Set by your organization." : "Optional. Leave empty to sign in with Microsoft Graph Command Line Tools. Set your own app registration when that app is blocked in the tenant.", advClient);

            bManual = SmallButton("Add without signing in", delegate { AddByHand(); });
            bManual.AutoWidth();
            bManual.Width += Dpi.S(8);
            rowManual = new SettingRow(Glyphs3.Add, "Add without signing in", "Adds the tenant from the details above, with the name and sender below. NotifyVice signs in the first time you use it.", new ButtonStrip(bManual));

            rowStatus = new SettingRow(Glyphs.Info, "Status", "", null);
            rowSigned = new SettingRow(Glyphs.Shield, "Connected", "", null);
            name.BackColor = sender.BackColor = t.Field;
            name.ForeColor = sender.ForeColor = t.Text;
            name.HandleCreated += delegate { MainForm.Cue(name, "for example Fabrikam"); };
            sender.HandleCreated += delegate { MainForm.Cue(sender, "for example Fabrikam IT"); };
            rowName = new SettingRow(Glyphs3.Edit, "Name", "What NotifyVice shows, such as the customer name. Filled in from the tenant when you sign in.", name);
            rowSender = new SettingRow(Glyphs3.Bell, "Sender", "Shown on every message. Filled in from the tenant when you sign in. Can be changed per message.", sender);

            bClose.Text = "Cancel";
            bClose.Primary = false;
            bClose.ApplyTheme(t);
            bAdd.Primary = true;
            bAdd.Dock = DockStyle.Right;
            bAdd.Width = Math.Max(bAdd.Width, Dpi.S(110));
            bAdd.ApplyTheme(t);
            bAdd.Click += Safe.Wrap(delegate { Finish(); });
            Panel gap = new Panel();
            gap.Dock = DockStyle.Right;
            gap.Width = Dpi.S(8);
            footer.Controls.Add(gap);
            footer.Controls.Add(bAdd);
            footer.Controls.SetChildIndex(bAdd, 0);
            footer.Controls.SetChildIndex(gap, 1);
            Render();
        }

        static TextBox Box(int width)
        {
            TextBox b = new TextBox();
            b.Width = width;
            b.Font = Fonts.Ui;
            b.BorderStyle = BorderStyle.FixedSingle;
            return b;
        }

        void Render()
        {
            ClearItems();
            bAdd.Visible = found;
            if (!found)
            {
                Add(tConnect);
                Add(rowMicrosoft);
                Add(tFind);
                Add(rowFind);
                Add(rowAdvanced);
                if (advanced)
                {
                    Add(rowId);
                    Add(rowClient);
                    Add(rowName);
                    Add(rowSender);
                    Add(rowManual);
                }
                bAdvanced.Text = advanced ? "Hide" : "Advanced";
                bAdvanced.AutoWidth();
                bAdvanced.Width += Dpi.S(8);
                if (statusText.Length > 0)
                {
                    rowStatus.Desc = statusText;
                    Add(rowStatus);
                }
            }
            else
            {
                Add(tSigned);
                Add(rowSigned);
                Add(tDetails);
                Add(rowName);
                Add(rowSender);
            }
            if (IsHandleCreated) Relayout();
        }

        void Say(string text)
        {
            statusText = text ?? "";
            Render();
        }

        string ClientIdOrNull()
        {
            string cid = advClient.Text.Trim();
            Guid g;
            if (advClient.Enabled && cid.Length > 0 && !Guid.TryParse(cid, out g))
            {
                advanced = true;
                Render();
                MessageBox.Show(this, "The client ID must be a GUID, or empty.", "NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                advClient.Focus();
                return null;
            }
            return advClient.Enabled ? cid : "";
        }

        void MicrosoftSignIn()
        {
            if (finding) return;
            string cid = ClientIdOrNull();
            if (cid == null) return;
            string typed = advId.Text.Trim();
            if (typed.Length > 0 && !Tenant.IsValidId(typed))
            {
                advanced = true;
                Render();
                MessageBox.Show(this, "Enter a tenant ID, such as 72f988bf-86f1-41af-91ab-2d7cd011db47, or a domain such as contoso.onmicrosoft.com, or leave it empty.", "NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                advId.Focus();
                return;
            }
            SignInTo(typed, cid, null, true);
        }

        // Resolves the tenant ID of the address without signing in, then signs in to that tenant.
        void FindTenant()
        {
            if (finding) return;
            string typed = address.Text.Trim();
            string d = TenantLookup.DomainOf(typed);
            if (d == null)
            {
                Say("Enter an email address such as anna@fabrikam.com, or a domain such as fabrikam.com.");
                address.Focus();
                return;
            }
            string cid = ClientIdOrNull();
            if (cid == null) return;
            finding = true;
            bFind.Enabled = false;
            Say("Looking for the tenant of " + d + "…");
            string hint = TenantLookup.IsEmail(typed) ? typed : null;
            Thread th = new Thread(delegate ()
            {
                string id = null, err = null;
                try { id = TenantLookup.Resolve(d); }
                catch (Exception ex) { err = ex.Message; }
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        try
                        {
                            finding = false;
                            bFind.Enabled = true;
                            if (id == null) { Say(err ?? TenantLookup.NoTenantText); return; }
                            Say("");
                            SignInTo(id, cid, hint, hint == null);
                        }
                        catch (Exception ex) { Safe.Report(ex); }
                    });
                }
                catch (Exception) { }
            });
            th.IsBackground = true;
            th.Start();
        }

        // Opens the sign-in window. An empty tenant means the organizations sign-in, where the person picks the account.
        void SignInTo(string tenantOrEmpty, string cid, string loginHint, bool selectAccount)
        {
            Guid tmp;
            Tenant probe = new Tenant();
            probe.Id = tenantOrEmpty;
            probe.Name = tenantOrEmpty.Length > 0 && !Guid.TryParse(tenantOrEmpty, out tmp) ? tenantOrEmpty : "Microsoft 365";
            probe.ClientId = cid;
            using (SignInDialog d = new SignInDialog(theme, probe))
            {
                d.LoginHint = loginHint;
                d.SelectAccount = selectAccount;
                if (d.ShowDialog(this) != DialogResult.OK || d.Api == null || d.Session == null) return;
                ShowResult(d.Api, d.Session, d.MethodUsed, tenantOrEmpty, cid);
            }
        }

        // Adds the tenant from the Advanced fields without signing in. The first use asks for the sign-in.
        void AddByHand()
        {
            if (finding) return;
            string tid = advId.Text.Trim();
            if (!Tenant.IsValidId(tid))
            {
                advanced = true;
                Render();
                MessageBox.Show(this, "Enter a tenant ID, such as 72f988bf-86f1-41af-91ab-2d7cd011db47, or a domain such as contoso.onmicrosoft.com.", "NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                advId.Focus();
                return;
            }
            string cid = ClientIdOrNull();
            if (cid == null) return;
            Tenant have = TenantLookup.Find(list, tid);
            if (have != null)
            {
                MessageBox.Show(this, have.Label + " is already in the list.", "NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Tenant t = new Tenant();
            t.Id = tid;
            t.Name = name.Text.Trim().Length > 0 ? name.Text.Trim() : tid;
            t.Sender = sender.Text.Trim();
            t.ClientId = cid;
            Added = new TenantAdded();
            Added.Tenant = t;
            DialogResult = DialogResult.OK;
            Close();
        }

        void ShowResult(GraphTenant g, GraphSession s, string method, string known, string cid)
        {
            Guid tmp;
            string id = !string.IsNullOrEmpty(s.TenantId) ? s.TenantId : (Guid.TryParse(known, out tmp) ? known : "");
            // The account's own domain is only a name to show. A guest account has the domain of another tenant.
            string dom = !string.IsNullOrEmpty(s.DefaultDomain) ? s.DefaultDomain : (TenantLookup.DomainOfAccount(s.Account) ?? "");
            if (id.Length == 0)
            {
                Say("NotifyVice could not read the tenant ID from the sign-in. Try again, or open Advanced and use Add without signing in.");
                return;
            }
            string label = TenantLookup.SuggestName(s.TenantName, dom.Length > 0 ? dom : id);
            List<Tenant> saved = new List<Tenant>(list);
            List<string> verified = new List<string>(s.VerifiedDomains);
            finding = true;
            Say("Checking the tenant list…");
            Thread th = new Thread(delegate ()
            {
                Tenant have = null;
                try { have = TenantLookup.FindExisting(saved, id, verified, TenantLookup.Resolve); }
                catch (Exception) { }
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        try
                        {
                            finding = false;
                            Say("");
                            ShowChecked(g, s, method, cid, id, dom, label, have);
                        }
                        catch (Exception ex) { Safe.Report(ex); }
                    });
                }
                catch (Exception) { }
            });
            th.IsBackground = true;
            th.Start();
        }

        void ShowChecked(GraphTenant g, GraphSession s, string method, string cid, string id, string dom, string label, Tenant have)
        {
            if (have != null)
            {
                MessageBox.Show(this, have.Label + " is already in the list.", "NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Added = new TenantAdded();
                Added.Tenant = have;
                Added.Api = g;
                Added.MethodUsed = method;
                Added.Existing = true;
                DialogResult = DialogResult.OK;
                Close();
                return;
            }
            api = g;
            methodUsed = method;
            tenantId = id.ToLowerInvariant();
            clientForTenant = cid;
            rowSigned.Title = "Connected to " + label;
            rowSigned.Desc = "Signed in as " + (s.Account.Length > 0 ? s.Account : "an administrator") + " to " + label + (dom.Length > 0 && dom != label ? " (" + dom + ")" : "") + ".";
            name.Text = label;
            sender.Text = label;
            found = true;
            statusText = "";
            Render();
            name.Focus();
            name.SelectAll();
        }

        void Finish()
        {
            if (api == null) return;
            string n = name.Text.Trim();
            if (n.Length == 0)
            {
                MessageBox.Show(this, "Enter a name for the tenant.", "NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                name.Focus();
                return;
            }
            Tenant t = new Tenant();
            t.Name = n;
            t.Id = tenantId;
            t.Sender = sender.Text.Trim();
            t.ClientId = clientForTenant ?? "";
            Added = new TenantAdded();
            Added.Tenant = t;
            Added.Api = api;
            Added.MethodUsed = methodUsed;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
