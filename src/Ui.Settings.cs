namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Runtime.InteropServices;
    using System.Windows.Forms;

    // Settings: the subjects on the left, one page on the right and a search over all of them.
    public sealed class SettingsDialog : PageForm
    {
        public event EventHandler ThemeChanged;
        // The layout the user chose here, "new" or "classic", or null. Applied through AppHooks.SetLayout when the window closes.
        public string LayoutChosen;
        // Off for screenshots, so the subject shown is not saved.
        public static bool RememberPage = true;

        static readonly string[] PageGlyphs = { Glyphs2.Palette, Glyphs2.Settings, Glyphs3.Message, Glyphs3.Lock, Glyphs3.Org, Glyphs.Log, Glyphs2.Sync, Glyphs.Shield, Glyphs.Info };

        readonly ISettingStore store = new PrefsSettingStore();
        readonly SubjectList subjects;
        readonly Panel head = new Panel();
        readonly TextBox search = new TextBox();
        readonly Dictionary<string, List<Control>> built = new Dictionary<string, List<Control>>();
        readonly Dictionary<string, SettingsHeader> headers = new Dictionary<string, SettingsHeader>();
        readonly Dictionary<string, SettingRow> rows = new Dictionary<string, SettingRow>();
        readonly Dictionary<string, Control> cards = new Dictionary<string, Control>();
        readonly List<Control> results = new List<Control>();
        string current;
        SettingRow lit;
        Control pendingScroll;
        bool quiet;
        SettingRow logViceRow, brandRow, checkRow;

        public SettingsDialog(Theme t) : this(t, null)
        {
        }

        public SettingsDialog(Theme t, string page) : base("NotifyVice settings", t)
        {
            subjects = new SubjectList(SettingsCatalog.Pages, PageGlyphs);
            subjects.Dock = DockStyle.Left;
            subjects.Width = Dpi.S(208);
            subjects.ApplyTheme(t);
            subjects.Picked += Safe.Wrap(delegate
            {
                quiet = true;
                search.Text = "";
                quiet = false;
                ShowPage(subjects.Selected, null);
            });
            head.Dock = DockStyle.Top;
            head.Height = Dpi.S(52);
            search.BorderStyle = BorderStyle.FixedSingle;
            search.Font = Fonts.Ui;
            head.Paint += delegate (object s, PaintEventArgs e)
            {
                Draw.Text(e.Graphics, SearchLabel, Fonts.Ui, new Rectangle(Dpi.S(16), 0, search.Left - Dpi.S(16), head.Height), theme.Text2, Draw.Line);
            };
            search.Location = new Point(Dpi.S(16) + Draw.Measure(SearchLabel, Fonts.Ui).Width + Dpi.S(12), Dpi.S(14));
            search.TextChanged += Safe.Wrap(delegate { if (!quiet) Searched(); });
            search.KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter && search.Text.Trim().Length > 0)
                {
                    e.Handled = e.SuppressKeyPress = true;
                    List<SettingDef> hits = Hits(search.Text);
                    if (hits.Count > 0) Open(hits[0]);
                }
                else if (e.KeyCode == Keys.Down) { e.Handled = true; subjects.Focus(); }
            };
            head.Controls.Add(search);
            HandleCreated += delegate
            {
                try { SendMessage(search.Handle, 0x1501, (IntPtr)1, "Name or description (Ctrl+F)"); } catch (Exception) { }
            };
            Controls.Add(subjects);
            Controls.Add(head);
            Resize += delegate { Fit(); };
            PaintChrome(t);
            Fit();
            ActiveControl = search;
            string first = SettingsCatalog.Page(page) != null ? SettingsCatalog.Page(page).Id : SettingsCatalog.Remembered(Prefs.Get(SettingsCatalog.LastPagePref, null));
            ShowPage(first, null);
        }

        const string SearchLabel = "Search";

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        public string CurrentPage
        {
            get { return current; }
        }

        void PaintChrome(Theme t)
        {
            head.BackColor = t.Bg;
            head.Invalidate();
            search.BackColor = t.Field;
            search.ForeColor = t.Text;
            subjects.ApplyTheme(t);
        }

        void ApplyNewTheme(Theme t)
        {
            Retheme(t);
            PaintChrome(t);
            foreach (KeyValuePair<string, List<Control>> p in built)
                foreach (Control c in p.Value) { IThemed th = c as IThemed; if (th != null) th.ApplyTheme(t); }
            if (ThemeChanged != null) ThemeChanged(this, EventArgs.Empty);
        }

        // Narrow windows keep only the icons or first letters of the subjects.
        void Fit()
        {
            bool narrow = ClientSize.Width < Dpi.S(700);
            subjects.Compact = narrow;
            subjects.Width = narrow ? Dpi.S(60) : Dpi.S(208);
            search.Width = Math.Max(Dpi.S(120), Math.Min(Dpi.S(380), ClientSize.Width - search.Left - Dpi.S(16)));
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (pendingScroll != null) { ScrollTo(pendingScroll); pendingScroll = null; }
        }

        protected override bool ProcessCmdKey(ref System.Windows.Forms.Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape && search.Text.Length > 0)
            {
                search.Text = "";
                return true;
            }
            if (keyData == (Keys.Control | Keys.F))
            {
                search.Focus();
                search.SelectAll();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        public void ShowPage(string id, string highlight)
        {
            if (SettingsCatalog.Page(id) == null) id = SettingsCatalog.Appearance;
            if (lit != null) { lit.Highlight = false; lit.Invalidate(); lit = null; }
            current = id;
            subjects.Selected = id;
            ClearResults();
            ClearItems();
            foreach (Control c in Built(id)) Add(c);
            RefreshMarks();
            Relayout();
            if (RememberPage) Prefs.Set(SettingsCatalog.LastPagePref, id);
            SettingRow row;
            Control card;
            if (highlight != null && rows.TryGetValue(highlight, out row) && cards.TryGetValue(highlight, out card))
            {
                row.Highlight = true;
                row.Invalidate();
                lit = row;
                if (Visible) ScrollTo(card);
                else pendingScroll = card;
            }
        }

        List<Control> Built(string id)
        {
            List<Control> l;
            if (built.TryGetValue(id, out l)) return l;
            SettingPage p = SettingsCatalog.Page(id);
            SettingsHeader h = new SettingsHeader(p.Title, p.Summary);
            string page = id;
            h.Reset.Click += Safe.Wrap(delegate { ResetPage(page); });
            headers[id] = h;
            l = new List<Control>();
            l.Add(h);
            switch (id)
            {
                case SettingsCatalog.Appearance: BuildAppearance(l); break;
                case SettingsCatalog.General: BuildGeneral(l); break;
                case SettingsCatalog.Messages: BuildMessages(l); break;
                case SettingsCatalog.SignIn: BuildSignIn(l); break;
                case SettingsCatalog.Branding: BuildBranding(l); break;
                case SettingsCatalog.LogVice: BuildLogVice(l); break;
                case SettingsCatalog.Updates: BuildUpdates(l); break;
                case SettingsCatalog.Data: BuildData(l); break;
                case SettingsCatalog.Needs: BuildNeeds(l); break;
            }
            // Rows that other parts of NotifyVice make are matched by their title.
            foreach (Control c in l)
            {
                SettingRow r = RowOf(c);
                if (r == null || rows.ContainsValue(r)) continue;
                foreach (SettingDef d in SettingsCatalog.On(id))
                {
                    if ((d.Row ?? d.Title) != r.Title || rows.ContainsKey(d.Id)) continue;
                    rows[d.Id] = r;
                    cards[d.Id] = c;
                    r.WrapAccessory = true;
                    r.MoreToggled += delegate { Relayout(); };
                    break;
                }
            }
            built[id] = l;
            return l;
        }

        static SettingRow RowOf(Control c)
        {
            SettingRow r = c as SettingRow;
            if (r != null) return r;
            foreach (Control k in c.Controls) { r = k as SettingRow; if (r != null) return r; }
            return null;
        }

        // Registers the row of a setting, with its description from the catalog when the row has none.
        SettingRow Bind(string id, SettingRow row)
        {
            SettingDef d = SettingsCatalog.Find(id);
            if (row.Desc == null) row.Desc = d.Summary;
            if (row.More == null) row.More = d.More;
            row.WrapAccessory = true;
            rows[id] = row;
            cards[id] = row;
            row.MoreToggled += delegate { Relayout(); };
            Watch(row.Accessory);
            return row;
        }

        // The changed marks follow every change of a toggle, a choice or a field.
        void Watch(Control c)
        {
            Toggle tg = c as Toggle;
            if (tg != null) { tg.Changed += delegate { RefreshMarks(); }; return; }
            Segmented sg = c as Segmented;
            if (sg != null) { sg.Changed += delegate { RefreshMarks(); }; return; }
            ThemePicker tp = c as ThemePicker;
            if (tp != null) { tp.Changed += delegate { RefreshMarks(); }; return; }
            TextBox tb = c as TextBox;
            if (tb != null) tb.TextChanged += delegate { RefreshMarks(); };
        }

        void RefreshMarks()
        {
            foreach (SettingDef d in SettingsCatalog.All)
            {
                SettingRow r;
                if (!rows.TryGetValue(d.Id, out r)) continue;
                bool m = d.Changed(store);
                if (m != r.Marked) { r.Marked = m; r.Invalidate(); }
            }
            List<string> pages = new List<string>();
            foreach (SettingPage p in SettingsCatalog.Pages) if (SettingsCatalog.ChangedOn(p.Id, store).Count > 0) pages.Add(p.Id);
            subjects.SetChanged(pages);
            foreach (KeyValuePair<string, SettingsHeader> kv in headers) UpdateHeader(kv.Key, kv.Value);
        }

        void UpdateHeader(string page, SettingsHeader h)
        {
            bool can = SettingsCatalog.Resettable(page);
            int n = SettingsCatalog.ChangedOn(page, store).Count;
            h.Reset.Visible = can;
            h.Reset.Enabled = n > 0;
            h.NoteMark = n > 0;
            if (!can) h.Note = "Nothing here is reset.";
            else if (n > 0) h.Note = "Changed from the default. Reset puts back the defaults of this page.";
            else h.Note = "Every setting here has its default.";
            h.Invalidate();
        }

        void ResetPage(string page)
        {
            List<SettingDef> changed = SettingsCatalog.ChangedOn(page, store);
            if (changed.Count == 0) return;
            List<string> names = new List<string>();
            foreach (SettingDef d in changed) names.Add(d.Title);
            string what = string.Join(", ", names.ToArray());
            if (MessageBox.Show(this, "Put back the default of " + what + "? Your tenants are not changed.", "Reset " + SettingsCatalog.Page(page).Title, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            bool themeChanged = changed.Contains(SettingsCatalog.Find("theme"));
            SettingsCatalog.Reset(page, store);
            // The page is made again, so its controls show the defaults.
            List<Control> old;
            if (built.TryGetValue(page, out old))
            {
                built.Remove(page);
                headers.Remove(page);
                foreach (SettingDef d in SettingsCatalog.On(page)) { rows.Remove(d.Id); cards.Remove(d.Id); }
            }
            ShowPage(page, null);
            if (themeChanged) ApplyNewTheme(Theme.Named(Theme.SavedName()));
            if (page == SettingsCatalog.Appearance && AppHooks.SetLayout != null && LayoutChoice.FromPolicy(NotifyPolicy.Live) == null) LayoutChosen = "classic";
            if (old != null) foreach (Control c in old) c.Dispose();
        }

        // ---------- search ----------

        void Searched()
        {
            string text = search.Text.Trim();
            if (text.Length == 0) { ShowPage(current, null); return; }
            if (lit != null) { lit.Highlight = false; lit.Invalidate(); lit = null; }
            subjects.Selected = null;
            ClearResults();
            ClearItems();
            List<SettingDef> hits = Hits(text);
            SettingsHeader h = new SettingsHeader("Search", hits.Count == 0
                ? "No setting matches “" + text + "”."
                : hits.Count + (hits.Count == 1 ? " setting matches “" : " settings match “") + text + "”. Enter opens the first.");
            h.Reset.Visible = false;
            results.Add(h);
            foreach (SettingDef d in hits)
            {
                SettingDef one = d;
                SettingPage p = SettingsCatalog.Page(d.Page);
                FlatButton show = SmallButton("Show", delegate { Open(one); });
                SettingRow r = new SettingRow(PageGlyphs[Array.IndexOf(SettingsCatalog.Pages, p)], d.Title, p.Title + ": " + d.Summary, show);
                r.Marked = d.Changed(store);
                results.Add(r);
            }
            foreach (Control c in results) Add(c);
            Relayout();
        }

        void ClearResults()
        {
            if (results.Count == 0) return;
            ClearItems();
            foreach (Control c in results) c.Dispose();
            results.Clear();
        }

        void Open(SettingDef d)
        {
            quiet = true;
            search.Text = "";
            quiet = false;
            ShowPage(d.Page, d.Id);
        }

        // The settings that match, without the ones whose part of the program is not there (no hook).
        static List<SettingDef> Hits(string text)
        {
            List<SettingDef> all = SettingsCatalog.Search(text), l = new List<SettingDef>();
            foreach (SettingDef d in all) if (Available(d.Id)) l.Add(d);
            return l;
        }

        static bool Available(string id)
        {
            switch (id)
            {
                case "layout": return AppHooks.SetLayout != null;
                case "tenants": return AppHooks.ManageTenants != null;
                case "usage": return AppHooks.UsageOn != null && AppHooks.SetUsage != null;
                default: return true;
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (refresh != null) { refresh.Stop(); refresh.Dispose(); refresh = null; }
            base.OnFormClosed(e);
            string chosen = LayoutChosen;
            if (chosen != null && AppHooks.SetLayout != null && (AppHooks.CurrentLayout == null || AppHooks.CurrentLayout() != chosen)) AppHooks.SetLayout(chosen);
        }

        // ---------- the pages ----------

        const string Locked = "Set by your organization.";

        static SettingRow Lock(SettingRow r)
        {
            r.Desc = Locked;
            if (r.Accessory != null) r.Accessory.Enabled = false;
            return r;
        }

        void BuildAppearance(List<Control> l)
        {
            ThemePicker segTheme = new ThemePicker(Palettes.Choices);
            segTheme.SelectedName = Theme.SavedName();
            segTheme.Changed += Safe.Wrap(delegate
            {
                Prefs.Set("Theme", segTheme.SelectedName);
                ApplyNewTheme(Theme.Named(segTheme.SelectedName));
            });
            l.Add(Bind("theme", new SettingRow(Glyphs2.Palette, "Theme", null, segTheme)));

            if (AppHooks.SetLayout != null)
            {
                string policyLayout = LayoutChoice.FromPolicy(NotifyPolicy.Live);
                bool fixedByPolicy = policyLayout != null;
                string now = fixedByPolicy ? policyLayout : AppHooks.CurrentLayout != null ? AppHooks.CurrentLayout() : Prefs.Get("Layout", "classic");
                Segmented seg = new Segmented("Classic", "New");
                seg.Selected = string.Equals(now, "new", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
                seg.Changed += Safe.Wrap(delegate
                {
                    LayoutChosen = seg.Selected == 1 ? "new" : "classic";
                    Prefs.Set("Layout", LayoutChosen);
                });
                SettingRow row = new SettingRow(Glyphs2.Apps, "Layout", null, seg);
                if (fixedByPolicy) Lock(row);
                l.Add(Bind("layout", row));
            }
            Toggle fold = new Toggle();
            fold.On = Prefs.GetBool("ShellFold", false);
            fold.Changed += Safe.Wrap(delegate { Prefs.SetBool("ShellFold", fold.On); });
            l.Add(Bind("shellfold", new SettingRow(Glyphs2.Back, "Start with the sidebar folded", null, fold)));
        }

        void BuildGeneral(List<Control> l)
        {
            Toggle start = new Toggle();
            start.On = Prefs.GetBool("StartPage", true);
            start.Changed += Safe.Wrap(delegate { Prefs.SetBool("StartPage", start.On); });
            l.Add(Bind("startpage", new SettingRow(Glyphs2.Help, "Show the start page when NotifyVice opens", null, start)));
        }

        void BuildMessages(List<Control> l)
        {
            Segmented hours = new Segmented("4 h", "1 day", "3 days", "1 week");
            int[] hourValues = { 4, 24, 72, 168 };
            int hi = Array.IndexOf(hourValues, Prefs.GetInt("ExpiryHours", 24));
            hours.Selected = hi < 0 ? 1 : hi;
            hours.Changed += Safe.Wrap(delegate { Prefs.Set("ExpiryHours", Cli.Num(hourValues[hours.Selected])); });
            Toggle assign = new Toggle();
            assign.On = Prefs.GetBool("AlsoAssign", true);
            assign.Changed += Safe.Wrap(delegate { Prefs.SetBool("AlsoAssign", assign.On); });
            l.Add(Bind("expiry", new SettingRow(Glyphs2.Clock, "Show for", null, hours)));
            l.Add(Bind("alsoassign", new SettingRow(Glyphs3.Globe, "Also reach devices that are off", null, assign)));
            l.Add(Bind("cleanup", CleanupRow()));
        }

        SettingRow CleanupRow()
        {
            int policy = Cleanup.PolicyDays(NotifyPolicy.Live) ?? -1;
            int now = policy >= 0 ? policy : Cleanup.Days(new PrefsSettingStore(), null);
            int at = Array.IndexOf(Cleanup.Choices, now);
            // A value that the policy sets and the choices do not have is shown as one more choice.
            Segmented days = at < 0 && policy > 0
                ? new Segmented("Off", "3 days", "7 days", "14 days", "30 days", Txt.Plural(policy, "day", "days"))
                : new Segmented("Off", "3 days", "7 days", "14 days", "30 days");
            days.Selected = at >= 0 ? at : (policy > 0 ? Cleanup.Choices.Length : 0);
            days.Changed += Safe.Wrap(delegate { if (days.Selected < Cleanup.Choices.Length) Prefs.Set(Cleanup.PrefKey, Cli.Num(Cleanup.Choices[days.Selected])); });
            SettingRow row = new SettingRow(Glyphs3.Delete, "Clean up expired messages", null, days);
            if (policy >= 0)
            {
                Lock(row);
                row.Desc = Locked + " " + (policy == 0 ? "Expired messages are not cleaned up automatically." : "Expired messages are cleaned up " + Txt.Plural(policy, "day", "days") + " after they expire.");
            }
            return row;
        }

        void BuildSignIn(List<Control> l)
        {
            string policy = SignInMethods.Normalize(NotifyPolicy.Text(NotifyPolicy.Live, NotifyPolicy.SignInMethod));
            string current = SignInMethods.Resolve(policy, Prefs.Get("SignInMethod", null));
            Segmented method = new Segmented("Browser", "Code");
            method.Selected = current == SignInMethods.DeviceCode ? 1 : 0;
            method.Changed += Safe.Wrap(delegate { Prefs.Set("SignInMethod", method.Selected == 1 ? "DeviceCode" : "Browser"); });
            SettingRow mrow = new SettingRow(Glyphs3.Lock, "Sign in with", null, method);
            if (policy != null) Lock(mrow);
            l.Add(Bind("signinmethod", mrow));

            if (AppHooks.ManageTenants != null)
            {
                SettingRow trow = null;
                FlatButton bManage = SmallButton("Manage tenants", delegate
                {
                    AppHooks.ManageTenants(this);
                    trow.Desc = TenantText();
                    Relayout();
                });
                trow = new SettingRow(Glyphs3.Org, "Tenants", TenantText(), new ButtonStrip(bManage));
                l.Add(Bind("tenants", trow));
            }

            string pid = NotifyPolicy.ClientId(NotifyPolicy.Live);
            SettingRow crow = new SettingRow(Glyphs3.Link, "Sign-in app (client ID)", pid != null ? Locked : null, null);
            l.Add(Bind("clientid", crow));
        }

        static string TenantText()
        {
            int n = 0;
            try { n = Tenant.Load().Count; } catch (Exception) { }
            return (n == 0 ? "No tenant is saved yet." : n == 1 ? "One tenant is saved." : n + " tenants are saved.") + " Add, change or remove tenants and the sign-in app of each.";
        }

        void BuildBranding(List<Control> l)
        {
            FlatButton bBrowse = SmallButton("Browse", delegate
            {
                using (FolderBrowserDialog d = new FolderBrowserDialog())
                {
                    d.Description = "Choose the folder with the team's brands, such as a synced Teams or OneDrive folder.";
                    d.SelectedPath = Brand.Root;
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    Prefs.Set("BrandFolder", d.SelectedPath);
                }
                UpdateBrandFolder();
                RefreshMarks();
            });
            FlatButton bReset = SmallButton("Reset", delegate
            {
                Prefs.Set("BrandFolder", null);
                UpdateBrandFolder();
                RefreshMarks();
            });
            brandRow = new SettingRow(Glyphs2.Folder, "Brand folder", "", new ButtonStrip(bBrowse, bReset));
            brandRow.MonoDesc = true;
            l.Add(Bind("brandfolder", brandRow));
            UpdateBrandFolder();
        }

        void UpdateBrandFolder()
        {
            brandRow.Desc = Brand.Root + "\nWhere brands are kept. Choose a synced Teams or OneDrive folder to share the brands with the team.";
            if (IsHandleCreated) Relayout();
        }

        void BuildLogVice(List<Control> l)
        {
            FlatButton bBrowse = SmallButton("Browse", delegate { Browse(); });
            FlatButton bClear = SmallButton("Clear", delegate
            {
                Prefs.Set("LogVicePath", null);
                UpdateLogVice();
                RefreshMarks();
            });
            logViceRow = new SettingRow(Glyphs2.Folder, "LogVice", "", new ButtonStrip(bBrowse, bClear));
            l.Add(Bind("logvice", logViceRow));
            UpdateLogVice();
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
            RefreshMarks();
        }

        System.Windows.Forms.Timer refresh;

        string VersionText()
        {
            string s = "Version " + AppInfo.Version + ".";
            string status = AppHooks.UpdateStatus != null ? AppHooks.UpdateStatus() : null;
            return string.IsNullOrEmpty(status) ? s : s + " " + status;
        }

        void BuildUpdates(List<Control> l)
        {
            bool off = NotifyPolicy.IsOn(NotifyPolicy.Live, NotifyPolicy.DisableUpdateCheck);
            Toggle check = new Toggle();
            check.On = !off && Prefs.GetBool("UpdateCheck", true);
            check.Changed += Safe.Wrap(delegate { Prefs.SetBool("UpdateCheck", check.On); if (UpdatesUi.SettingChanged != null) UpdatesUi.SettingChanged(); });
            SettingRow crow = new SettingRow(Glyphs3.Globe, "Check for updates", null, check);
            if (off) Lock(crow);
            l.Add(Bind("updatecheck", crow));

            List<Control> buttons = new List<Control>();
            if (AppHooks.CheckNow != null)
            {
                buttons.Add(SmallButton("Check now", delegate
                {
                    checkRow.Desc = "Asking GitHub…";
                    Relayout();
                    AppHooks.CheckNow(this);
                    if (refresh == null)
                    {
                        refresh = new System.Windows.Forms.Timer();
                        refresh.Interval = 3000;
                        refresh.Tick += delegate
                        {
                            refresh.Stop();
                            checkRow.Desc = VersionText();
                            Relayout();
                        };
                    }
                    refresh.Stop();
                    refresh.Start();
                }));
            }
            if (AppHooks.WhatsNew != null) buttons.Add(SmallButton("What's new", delegate { AppHooks.WhatsNew(this); }));
            checkRow = new SettingRow(Glyphs.Info, "Version", VersionText(), buttons.Count > 0 ? new ButtonStrip(buttons.ToArray()) : null);
            l.Add(Bind("version", checkRow));
        }

        void BuildData(List<Control> l)
        {
            if (AppHooks.UsageOn != null && AppHooks.SetUsage != null)
            {
                bool off = NotifyPolicy.IsOn(NotifyPolicy.Live, NotifyPolicy.DisableUsageData);
                Toggle usage = new Toggle();
                usage.On = !off && AppHooks.UsageOn();
                usage.Changed += Safe.Wrap(delegate { AppHooks.SetUsage(usage.On); });
                SettingRow urow = new SettingRow(Glyphs.Shield, "Send anonymous usage data", null, usage);
                if (off) Lock(urow);
                l.Add(Bind("usage", urow));
                if (AppHooks.UsageWhatIsSent != null)
                {
                    FlatButton bSent = SmallButton("What is sent", delegate { AppHooks.UsageWhatIsSent(this); });
                    l.Add(new SettingRow(Glyphs.Info, "What is sent", "See the exact data before you decide. Nothing is sent while the setting above is off.", new ButtonStrip(bSent)));
                }
            }
            SettingRow store = new SettingRow(Glyphs2.Settings, "Where settings are stored", Prefs.Location, null);
            store.MonoDesc = true;
            l.Add(Bind("settingsfile", store));
            FlatButton bFolder = SmallButton("Open folder", delegate { MainForm.OpenPath(ActivityLog.Folder); });
            SettingRow log = new SettingRow(Glyphs3.History, "Activity log", ActivityLog.FilePath + "\nEverything NotifyVice creates, sends and deletes, with who did it, in the CMTrace format. A copy of each sent message and its devices is kept in the Sent folder next to it.", new ButtonStrip(bFolder));
            log.MonoDesc = true;
            l.Add(Bind("activitylog", log));
            List<string> pol = NotifyPolicy.Describe(NotifyPolicy.Live);
            l.Add(Bind("policies", new SettingRow(Glyphs3.Lock, "Policies", pol.Count == 0 ? "Your organization has set nothing for NotifyVice." : string.Join(" ", pol.ToArray()), null)));
        }

        void BuildNeeds(List<Control> l)
        {
            SettingRow perm = new SettingRow(Glyphs3.Lock, "Microsoft Graph permissions", "Delegated permissions, asked for when you sign in: " + string.Join(", ", GraphSession.Permissions) + ".", null);
            l.Add(Bind("needspermissions", perm));
            l.Add(Bind("needsrole", new SettingRow(Glyphs.Shield, "An Intune role", null, null)));
            l.Add(Bind("needslicences", new SettingRow(Glyphs3.Warning, "Licences", null, null)));
        }
    }
}
