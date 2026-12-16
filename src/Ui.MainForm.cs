namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Drawing;
    using System.Globalization;
    using System.IO;
    using System.Runtime.InteropServices;
    using System.Text;
    using System.Threading;
    using System.Windows.Forms;

    public sealed partial class MainForm : Form
    {
        const int TabCompose = 0, TabDevices = 1, TabSent = 2, TabActivity = 3;

        Theme theme;
        // True when the app was started with --demo. Then only the demo tenant is there.
        bool startedDemo;
        const string DemoId = "contoso.onmicrosoft.com";
        // True while the demo tenant, Contoso (demo), is the current one.
        bool demo
        {
            get { return tenant != null && tenant.Key == DemoId; }
        }
        bool busy;
        List<Tenant> tenants = new List<Tenant>();
        Tenant tenant;
        readonly Dictionary<string, ITenantApi> sessions = new Dictionary<string, ITenantApi>();
        List<Device> allDevices;
        List<Sent> sent = new List<Sent>();
        // Messages deleted in the made-up tenant. Nothing of it is kept on this PC.
        readonly List<Sent> demoArchive = new List<Sent>();
        readonly List<Activity> activities = new List<Activity>();
        readonly List<Group> targetGroups = new List<Group>();
        readonly ManualResetEvent closing = new ManualResetEvent(false);

        readonly BusyBar busyBar = new BusyBar();
        readonly List<IThemed> themed = new List<IThemed>();
        readonly Panel header = new Panel();
        readonly Label title = new Label();
        readonly Label subtitle = new Label();
        readonly FlowLayoutPanel toolbar = new FlowLayoutPanel();
        readonly Panel banner = new Panel();
        readonly Label bannerText = new Label();
        readonly FlatButton bBanner = new FlatButton("Sign in", Glyphs.Shield);
        readonly TabStrip tabs = new TabStrip();
        readonly Panel content = new Panel();
        readonly Panel statusBar = new Panel();
        readonly Label statusLeft = new Label();
        readonly Label statusRight = new Label();
        readonly Control[] views = new Control[4];
        readonly List<Control> bars = new List<Control>();
        readonly ToolTip tips = new ToolTip();
        FlatButton bTenant, bRefresh, bTheme, bSettings;

        // Compose
        readonly ColumnPanel form = new ColumnPanel();
        readonly TextBox tTitle = Box(false);
        readonly TextBox tBody = Box(true);
        readonly TextBox tSender = Box(false);
        readonly TextBox tLinkText = Box(false);
        readonly TextBox tLinkUrl = Box(false);
        readonly Segmented sSeverity = new Segmented("Information", "Warning", "Urgent");
        readonly Segmented sDisplay = new Segmented("Notification", "Window to confirm");
        readonly DateTimePicker dUntil = new DateTimePicker();
        readonly NumericUpDown nWait = new NumericUpDown();
        readonly Segmented sStyle = new Segmented("System", "Light", "Dark", "Vice");
        static readonly string[] Styles = { "system", "light", "dark", "vice" };
        readonly Segmented sTarget = new Segmented("All devices", "Groups", "Selected devices");
        readonly Segmented sWhen = new Segmented("Now", "At next check-in");
        readonly SettingRow rTarget = new SettingRow(Glyphs3.Globe, "", "", null);
        readonly FlatButton bGroups = new FlatButton("Choose groups", Glyphs3.People);
        readonly FlatButton bPickDevices = new FlatButton("Choose devices", Glyphs2.Device);
        SettingRow rWait, rWhen, rStyle, rBrand;
        readonly FlatButton bBrand = new FlatButton("No branding", Glyphs2.Palette);
        // Brand menu button and Manage brands sit in one strip in the Branding row.
        readonly FlatButton bBrands = new FlatButton("Manage brands", Glyphs3.Edit);
        readonly FlatButton bTest = new FlatButton("Test on this PC", Glyphs3.Play);
        Brand brand;
        readonly PreviewCard preview = new PreviewCard();
        readonly Panel previewHost = new Panel();
        readonly Label previewTitle = new Label();
        readonly FlatButton bSend = new FlatButton("Send", Glyphs3.Send);
        readonly FlatButton bNew = new FlatButton("New message", Glyphs3.Add);
        readonly Label sendNote = new Label();

        // Devices
        readonly Table<Device> devices = new Table<Device>();
        readonly TextBox search = new TextBox();
        readonly System.Windows.Forms.Timer searchTimer = new System.Windows.Forms.Timer();
        readonly Label deviceNote = new Label();
        readonly FlatButton bSendSelected = new FlatButton("Send to selected", Glyphs3.Send);

        // Sent
        readonly Table<Sent> messages = new Table<Sent>();
        readonly Table<Receipt> receipts = new Table<Receipt>();
        readonly Label receiptTitle = new Label();
        readonly FlatButton bResults = new FlatButton("Read results", Glyphs.Refresh);
        readonly FlatButton bResend = new FlatButton("Send again to waiting", Glyphs3.Send);
        readonly FlatButton bReuse = new FlatButton("Reuse", Glyphs3.Edit);
        readonly FlatButton bWithdraw = new FlatButton("Withdraw", Glyphs3.Cancel);
        readonly FlatButton bDelete = new FlatButton("Delete", Glyphs3.Delete);
        readonly FlatButton bTicket = new FlatButton("Copy for ticket", Glyphs.Copy);
        readonly FlatButton bExport = new FlatButton("Export", Glyphs.Export);
        readonly System.Windows.Forms.Timer resultTimer = new System.Windows.Forms.Timer();

        // Activity
        readonly Table<Activity> activity = new Table<Activity>();
        readonly Label activityTitle = new Label();
        readonly FlatButton bActivityLog = new FlatButton("Open the activity log in LogVice", Glyphs.Log);

        // A lost connection: the lists stay as they were read, and a banner offers Retry.
        bool lost, firstRead, binding;
        DateTime? lastRead;
        System.Windows.Forms.Timer retryTimer;
        // What --x options the start ignored. Shown once in the status bar.
        string startNote = "";

        // Parts that other files of this class fill in. A call to one that has no body compiles away.
        partial void OpenHelpMenu(Control anchor);
        partial void ShowShortcuts();
        partial void ShowCommandLine();
        partial void OpenProblem();
        partial void OpenFeature();
        partial void ShowWhatsNew();
        partial void CheckForUpdatesNow();
        partial void InitUpdates();
        partial void Count(string usageCounter);
        partial void InitUsage();
        partial void CopyForTicket();
        partial void ExportResults(bool html);
        partial void ExportSentList();
        partial void AddCleanupBar(Control host);
        partial void RefreshCleanup();
        partial void SentButtons(Sent s);
        partial void AutoCleanup(List<Sent> hist);
        partial void RunPendingCleanup();
        partial void RemoveFromList(Sent s);
        partial void ShowWelcome();
        partial void LookAround();
        partial void GoBack();
        partial void GoForward();
        partial void Remember();
        partial void BuildHeaderV3();
        partial void OpenPalette();
        partial void SwitchLayout(string layout);
        partial void ApplyStartLayout();

        public MainForm(bool demoMode)
        {
            startedDemo = demoMode;
            Safe.Reporter = delegate (Exception ex)
            {
                ProblemLog.Add(DateTime.Now, ex.Message);
                Telemetry.Crash(ex);
                Status("That did not work: " + ex.Message);
            };
            Safe.Status = delegate (string s) { Status(s); };
            Text = "NotifyVice";
            Icon = Program.AppIcon();
            Font = Fonts.Ui;
            KeyPreview = true;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(Dpi.S(1280), Dpi.S(840));
            MinimumSize = new Size(Dpi.S(960), Dpi.S(600));
            if (!ShellHostStart.Shot) LoadBounds();
            BuildHeader();
            BuildCompose();
            BuildDevices();
            BuildSent();
            BuildActivity();
            foreach (Control v in views)
            {
                v.Visible = false;
                content.Controls.Add(v);
            }
            Controls.Add(content);
            Controls.Add(tabs);
            Controls.Add(banner);
            busyBar.Dock = DockStyle.Top;
            Controls.Add(busyBar);
            themed.Add(busyBar);
            Controls.Add(header);
            Controls.Add(statusBar);
            // --theme is for this run only: nothing is saved, and a change in Settings replaces it.
            theme = Theme.Named(Program.Start.Theme ?? Theme.SavedName());
            Engine.Logged += OnLogged;
            ApplyTheme();
            tabs.SelectedChanged += Safe.Wrap(delegate { ShowView(); });
            ShowView();
            NewMessage(null);
            retryTimer = new System.Windows.Forms.Timer();
            retryTimer.Interval = ConnectionLost.RetrySeconds * 1000;
            retryTimer.Tick += Safe.Wrap(delegate { RetryTick(); });
            InitHooks();
            InitUpdates();
            InitUsage();
            Shown += Safe.Wrap(delegate
            {
                Start();
                if (Program.Start.Shot != null) ShotBegin();
            });
            ApplyStartLayout();
        }

        // What the other parts of the window ask for without knowing the window.
        void InitHooks()
        {
            AppHooks.UpdateStatus = UpdatesUi.StatusText;
            AppHooks.CheckNow = delegate { CheckForUpdatesNow(); };
            AppHooks.WhatsNew = delegate { ShowWhatsNew(); };
            AppHooks.UsageOn = delegate { return Telemetry.On; };
            AppHooks.SetUsage = Telemetry.SetOn;
            AppHooks.UsageAsked = Telemetry.MarkAsked;
            AppHooks.UsageWhatIsSent = Telemetry.ShowWhatIsSent;
            AppHooks.CurrentLayout = LayoutNow;
            AppHooks.SetLayout = delegate (string layout) { SwitchLayout(layout); };
            AppHooks.ManageTenants = delegate { ManageTenants(); };
            AppHooks.SearchSettings = SettingsCatalog.SearchPairs;
            AppHooks.OpenSettingsPage = delegate (IWin32Window owner, string pageId) { RunSettings(owner, pageId); };
        }

        // Counts a fact that UsageFacts turned into a counter name. Null means the fact is not one that is counted.
        void CountFact(string counter)
        {
            if (counter != null) Count(counter);
        }

        // Writes an error that the window showed into the list that Report a problem offers.
        static void Problem(string text)
        {
            ProblemLog.Add(DateTime.Now, text);
        }

        // ---------- building ----------

        void BuildHeader()
        {
            header.Dock = DockStyle.Top;
            header.Height = Dpi.S(64);
            title.Text = "NotifyVice";
            title.Font = Fonts.Title;
            title.AutoSize = true;
            title.Location = new Point(Dpi.S(20), Dpi.S(8));
            subtitle.AutoSize = true;
            subtitle.Font = Fonts.Small;
            subtitle.Location = new Point(Dpi.S(22), Dpi.S(38));
            toolbar.Dock = DockStyle.Right;
            toolbar.AutoSize = true;
            toolbar.WrapContents = false;
            toolbar.FlowDirection = FlowDirection.LeftToRight;
            toolbar.Padding = new Padding(0, Dpi.S(6), Dpi.S(12), 0);

            bTenant = Button("Tenant", Glyphs3.Org, delegate { TenantMenu(); });
            bRefresh = Button("Refresh", Glyphs.Refresh, delegate { Reload(); });
            bTheme = Button("", Glyphs.Theme, delegate { CycleTheme(); });
            bSettings = Button("", Glyphs2.Settings, delegate { OpenSettings(); });
            if (Fonts.Icons == null)
            {
                bTheme.Text = "Theme";
                bSettings.Text = "Settings";
            }
            Tip(bTenant, "Switch tenant, sign in or out, and manage tenants (Ctrl+T)");
            Tip(bRefresh, "Read devices and sent messages again (F5)");
            Tip(bTheme, "Change the theme");
            Tip(bSettings, "Settings (Ctrl+,)");
            foreach (FlatButton b in new FlatButton[] { bTenant, bRefresh, bTheme, bSettings })
            {
                b.Margin = new Padding(Dpi.S(2), 0, 0, 0);
                toolbar.Controls.Add(b);
            }
            header.Controls.Add(title);
            header.Controls.Add(subtitle);
            header.Controls.Add(toolbar);

            banner.Dock = DockStyle.Top;
            banner.Height = Dpi.S(48);
            banner.Padding = new Padding(Dpi.S(20), Dpi.S(8), Dpi.S(20), Dpi.S(8));
            banner.Visible = false;
            bannerText.Dock = DockStyle.Fill;
            bannerText.TextAlign = ContentAlignment.MiddleLeft;
            bannerText.AutoEllipsis = true;
            bBanner.Primary = true;
            bBanner.Dock = DockStyle.Right;
            bBanner.Click += Safe.Wrap(delegate { BannerAction(); });
            themed.Add(bBanner);
            banner.Controls.Add(bannerText);
            banner.Controls.Add(bBanner);

            tabs.Dock = DockStyle.Top;
            tabs.SetTabs("Compose", "Devices", "Sent", "Activity");
            themed.Add(tabs);

            content.Dock = DockStyle.Fill;
            content.Padding = new Padding(Dpi.S(16), Dpi.S(12), Dpi.S(16), Dpi.S(8));

            statusBar.Dock = DockStyle.Bottom;
            statusBar.Height = Dpi.S(28);
            statusBar.Padding = new Padding(Dpi.S(18), 0, Dpi.S(18), 0);
            statusLeft.Dock = DockStyle.Fill;
            statusLeft.TextAlign = ContentAlignment.MiddleLeft;
            statusLeft.AutoEllipsis = true;
            statusRight.Dock = DockStyle.Right;
            statusRight.AutoSize = true;
            statusRight.TextAlign = ContentAlignment.MiddleRight;
            statusRight.Padding = new Padding(0, Dpi.S(6), 0, 0);
            statusRight.Text = "NotifyVice " + Cli.Version;
            statusBar.Controls.Add(statusLeft);
            statusBar.Controls.Add(statusRight);
            BuildHeaderV3();
        }

        static TextBox Box(bool multi)
        {
            TextBox b = new TextBox();
            b.BorderStyle = BorderStyle.FixedSingle;
            b.Font = Fonts.Ui;
            b.Multiline = multi;
            if (multi)
            {
                b.ScrollBars = ScrollBars.Vertical;
                b.AcceptsReturn = true;
                b.WordWrap = true;
            }
            return b;
        }

        void BuildCompose()
        {
            tTitle.MaxLength = 120;
            tBody.MaxLength = 2000;
            tSender.MaxLength = 60;
            tLinkText.MaxLength = 40;
            tLinkUrl.MaxLength = 1000;
            tTitle.HandleCreated += delegate { Cue(tTitle, "Planned restart tonight at 22:00"); };
            tSender.HandleCreated += delegate { Cue(tSender, "Contoso IT"); };
            tLinkText.HandleCreated += delegate { Cue(tLinkText, "Read more"); };
            tLinkUrl.HandleCreated += delegate { Cue(tLinkUrl, "https://"); };
            dUntil.Format = DateTimePickerFormat.Custom;
            dUntil.CustomFormat = "yyyy-MM-dd  HH:mm";
            dUntil.Width = Dpi.S(200);
            dUntil.Font = Fonts.Ui;
            nWait.Minimum = 1;
            nWait.Maximum = 50;
            nWait.Value = 15;
            nWait.Width = Dpi.S(80);
            nWait.Font = Fonts.Ui;

            Panel link = new Panel();
            link.Height = tLinkUrl.PreferredHeight;
            tLinkText.Dock = DockStyle.Left;
            tLinkText.Width = Dpi.S(180);
            Panel gap = new Panel();
            gap.Dock = DockStyle.Left;
            gap.Width = Dpi.S(8);
            tLinkUrl.Dock = DockStyle.Fill;
            link.Controls.Add(tLinkUrl);
            link.Controls.Add(gap);
            link.Controls.Add(tLinkText);

            bGroups.Compact = true;
            bGroups.AutoWidth();
            bGroups.Click += Safe.Wrap(delegate { ChooseGroups(); });
            themed.Add(bGroups);
            bPickDevices.Compact = true;
            bPickDevices.AutoWidth();
            bPickDevices.Click += Safe.Wrap(delegate { tabs.Selected = TabDevices; search.Focus(); });
            themed.Add(bPickDevices);

            form.Add(new SectionTitle("Message"));
            form.Add(new EditorRow("Title", null, tTitle, tTitle.PreferredHeight));
            form.Add(new EditorRow("Message", "Plain text. Line breaks are kept.", tBody, Dpi.S(130)));
            form.Add(new SettingRow(Glyphs3.Warning, "Severity", "Warning and Urgent stay on screen until the user closes them.", sSeverity));
            form.Add(new SettingRow(Glyphs3.Bell, "Show as", "A Windows notification, or a window on top that the user must confirm, so you can see who read it.", sDisplay));
            rWait = new SettingRow(Glyphs2.Clock, "Wait for the button", "Minutes the window stays before it closes as not confirmed. At most 50, as a remediation stops after an hour.", nWait);
            form.Add(rWait);
            rStyle = new SettingRow(Glyphs2.Palette, "Window style", "System follows light or dark mode on the device. Vice uses the NotifyVice colours.", sStyle);
            form.Add(rStyle);
            bBrand.Compact = true;
            bBrand.Click += Safe.Wrap(delegate { BrandMenu(); });
            bBrands.Compact = true;
            bBrands.AutoWidth();
            bBrands.Click += Safe.Wrap(delegate { ManageBrands(); });
            themed.Add(bBrand);
            themed.Add(bBrands);
            rBrand = new SettingRow(Glyphs2.Palette, "Branding", "", new ButtonStrip(bBrand, bBrands));
            form.Add(rBrand);
            form.Add(new EditorRow("Sender", "Shown as the sender of the notification or the title of the window.", tSender, tSender.PreferredHeight));
            form.Add(new EditorRow("Link", "Optional. A button text and an https:// link, such as a status page or an article.", link, tLinkUrl.PreferredHeight));
            form.Add(new SettingRow(Glyphs2.Calendar, "Show until", "Devices that get the message later do not show it, and the notification is removed from the notification center then.", dUntil));
            form.Add(new SectionTitle("Send to"));
            form.Add(new SettingRow(Glyphs3.People, "Devices", "All Windows devices in Intune, Entra groups of devices or users, or the devices selected on the Devices tab.", sTarget));
            form.Add(rTarget);
            rWhen = new SettingRow(Glyphs3.Send, "When", "", sWhen);
            form.Add(rWhen);
            themed.Add(form);

            sStyle.Changed += Safe.Wrap(delegate { Prefs.Set("WindowStyle", Styles[sStyle.Selected]); });
            foreach (Segmented s in new Segmented[] { sSeverity, sDisplay, sTarget, sWhen, sStyle }) s.Changed += Safe.Wrap(delegate { ComposeChanged(); });
            foreach (TextBox b in new TextBox[] { tTitle, tBody, tSender, tLinkText, tLinkUrl }) b.TextChanged += delegate { UpdatePreview(); };
            nWait.ValueChanged += delegate { UpdatePreview(); };

            previewTitle.Text = "Preview";
            previewTitle.Font = Fonts.UiSemibold;
            previewTitle.Dock = DockStyle.Top;
            previewTitle.Height = Dpi.S(32);
            previewTitle.TextAlign = ContentAlignment.MiddleLeft;
            preview.Dock = DockStyle.Fill;
            Panel actions = new Panel();
            actions.Dock = DockStyle.Bottom;
            actions.Height = Dpi.S(96);
            actions.Padding = new Padding(0, Dpi.S(8), 0, 0);
            sendNote.Dock = DockStyle.Top;
            sendNote.Height = Dpi.S(40);
            sendNote.Font = Fonts.Small;
            sendNote.AutoEllipsis = true;
            Panel buttons = new Panel();
            buttons.Dock = DockStyle.Bottom;
            buttons.Height = Dpi.S(40);
            bSend.Primary = true;
            bSend.Dock = DockStyle.Right;
            bSend.Width = Math.Max(bSend.Width, Dpi.S(140));
            bSend.Click += Safe.Wrap(delegate { Send(); });
            bNew.Dock = DockStyle.Left;
            bNew.Click += Safe.Wrap(delegate { NewMessage(null); });
            bTest.Dock = DockStyle.Left;
            bTest.Click += Safe.Wrap(delegate { TestHere(); });
            Tip(bTest, "Show the message on this PC, the way a device shows it. No tenant or sign-in is needed");
            themed.Add(bTest);
            Panel tgap = new Panel();
            tgap.Dock = DockStyle.Left;
            tgap.Width = Dpi.S(8);
            Tip(bSend, "Check and send the message (Ctrl+Enter)");
            Tip(bNew, "Start again with an empty message");
            themed.Add(bSend);
            themed.Add(bNew);
            buttons.Controls.Add(bSend);
            buttons.Controls.Add(bTest);
            buttons.Controls.Add(tgap);
            buttons.Controls.Add(bNew);
            bars.Add(tgap);
            actions.Controls.Add(sendNote);
            actions.Controls.Add(buttons);
            previewHost.Padding = new Padding(Dpi.S(16), Dpi.S(4), Dpi.S(16), Dpi.S(16));
            previewHost.Controls.Add(preview);
            previewHost.Controls.Add(previewTitle);
            previewHost.Controls.Add(actions);
            bars.Add(actions);
            bars.Add(buttons);

            SplitContainer sp = new SplitContainer();
            sp.Dock = DockStyle.Fill;
            sp.Orientation = Orientation.Vertical;
            sp.SplitterWidth = Dpi.S(10);
            sp.FixedPanel = FixedPanel.Panel2;
            form.Dock = DockStyle.Fill;
            sp.Panel1.Controls.Add(form);
            previewHost.Dock = DockStyle.Fill;
            sp.Panel2.Controls.Add(Card(previewHost));
            Panel host = new Panel();
            host.Dock = DockStyle.Fill;
            host.Controls.Add(sp);
            host.Resize += delegate
            {
                try
                {
                    int want = Math.Min(Dpi.S(540), Math.Max(Dpi.S(380), host.Width * 2 / 5));
                    if (sp.Width > want + Dpi.S(300)) sp.SplitterDistance = sp.Width - want - sp.SplitterWidth;
                }
                catch (Exception) { }
            };
            views[TabCompose] = host;
        }

        void BuildDevices()
        {
            Panel filters = new Panel();
            filters.Dock = DockStyle.Top;
            filters.Height = Dpi.S(44);
            search.Width = Dpi.S(340);
            search.BorderStyle = BorderStyle.FixedSingle;
            search.Font = Fonts.Ui;
            search.Dock = DockStyle.Left;
            search.HandleCreated += delegate { Cue(search, "Search device, user, model or OS version (Ctrl+F)"); };
            searchTimer.Interval = 200;
            searchTimer.Tick += Safe.Wrap(delegate { searchTimer.Stop(); BindDevices(); });
            search.TextChanged += delegate { searchTimer.Stop(); searchTimer.Start(); };
            Panel searchHost = new Panel();
            searchHost.Dock = DockStyle.Left;
            searchHost.Width = Dpi.S(350);
            searchHost.Padding = new Padding(0, Dpi.S(6), Dpi.S(10), 0);
            searchHost.Controls.Add(search);
            deviceNote.Dock = DockStyle.Fill;
            deviceNote.TextAlign = ContentAlignment.MiddleLeft;
            deviceNote.AutoEllipsis = true;
            bSendSelected.Primary = true;
            bSendSelected.Dock = DockStyle.Right;
            bSendSelected.Click += Safe.Wrap(delegate { UseSelectedDevices(); });
            themed.Add(bSendSelected);
            Panel bw = new Panel();
            bw.Dock = DockStyle.Right;
            bw.Width = bSendSelected.Width;
            bw.Padding = new Padding(0, Dpi.S(4), 0, Dpi.S(8));
            bw.Controls.Add(bSendSelected);
            filters.Controls.Add(deviceNote);
            filters.Controls.Add(searchHost);
            filters.Controls.Add(bw);
            bars.Add(filters);
            bars.Add(searchHost);
            bars.Add(bw);

            devices.Col("Device", 150, delegate (Device d) { return d.Name; }).Fill = true;
            devices.Col("User", 220, delegate (Device d) { return d.User; }).Fill = true;
            devices.Col("Name", 150, delegate (Device d) { return d.UserName; });
            devices.Col("Model", 150, delegate (Device d) { return d.Model; });
            devices.Col("OS version", 130, delegate (Device d) { return d.OsVersion; }).Mono = true;
            devices.Col("Join", 110, delegate (Device d) { return d.JoinType; });
            devices.Col("Last check-in", 140, delegate (Device d) { return Txt.LocalShort(d.LastSyncUtc); });
            devices.MultiSelect = true;
            devices.ForeColor = delegate (Device d) { return Stale(d) ? theme.Text3 : Color.Empty; };
            devices.EmptyText = "Sign in to see the Windows devices of the tenant.";
            devices.SelectionChanged += delegate { DevicesSelected(); };
            devices.MenuExtras = delegate (ContextMenuStrip m, Device d)
            {
                Menus.Add(m, "Send a message to the selected devices", delegate { UseSelectedDevices(); });
                Menus.Separator(m);
                Menus.Add(m, "Copy device name", delegate { Menus.Copy(d.Name); });
                if (!string.IsNullOrEmpty(d.User)) Menus.Add(m, "Copy user", delegate { Menus.Copy(d.User); });
                Menus.Add(m, "Copy Intune device ID", delegate { Menus.Copy(d.Id); });
                Menus.Add(m, "Open in Intune", delegate { OpenUrl("https://intune.microsoft.com/#view/Microsoft_Intune_Devices/DeviceSettingsMenuBlade/~/overview/mdmDeviceId/" + d.Id); });
            };
            Panel host = new Panel();
            host.Dock = DockStyle.Fill;
            host.Controls.Add(Card(devices.Grid));
            host.Controls.Add(filters);
            views[TabDevices] = host;
            themed.Add(devices);
        }

        static bool Stale(Device d)
        {
            return d.LastSyncUtc.HasValue && DateTime.UtcNow - d.LastSyncUtc.Value > TimeSpan.FromDays(7);
        }

        void BuildSent()
        {
            messages.Col("Sent", 130, delegate (Sent s) { return Txt.LocalShort(s.CreatedUtc); });
            messages.Col("Title", 260, delegate (Sent s) { return s.Title; }).Fill = true;
            messages.Col("Severity", 90, delegate (Sent s) { return s.Message != null ? s.Message.Severity.ToString() : ""; });
            messages.Col("Shown as", 110, delegate (Sent s) { return s.Message == null ? "" : s.Message.Display == Display.Window ? "Window" : "Notification"; });
            messages.Col("To", 180, delegate (Sent s) { return s.TargetText; }).Fill = true;
            messages.Col("Until", 130, delegate (Sent s) { return s.Message != null ? Txt.LocalShort(s.Message.ExpiresUtc) : ""; });
            messages.Col("By", 160, delegate (Sent s) { return s.By; });
            messages.Col("Results", 200, delegate (Sent s) { return s.Deleted ? "Deleted from Intune" : s.Summary; });
            messages.ForeColor = delegate (Sent s) { return s.Deleted || (s.Message != null && s.Message.ExpiresUtc < DateTime.UtcNow) ? theme.Text3 : Color.Empty; };
            messages.EmptyText = "No messages sent from NotifyVice in this tenant.";
            messages.SelectionChanged += delegate { MessageSelected(true); };
            messages.MenuExtras = delegate (ContextMenuStrip m, Sent s)
            {
                if (s.Deleted)
                {
                    Menus.Add(m, "Copy for ticket", delegate { CopyForTicket(); });
                    Menus.Add(m, "Export results as CSV", delegate { ExportResults(false); });
                    Menus.Add(m, "Export results as HTML report", delegate { ExportResults(true); });
                    Menus.Add(m, "Export the list of sent messages", delegate { ExportSentList(); });
                    Menus.Separator(m);
                    Menus.Add(m, "Reuse as a new message", delegate { Reuse(s); });
                    Menus.Add(m, "Remove from this list…", delegate { DeleteSent(s); });
                    return;
                }
                Menus.Add(m, "Read results", delegate { ReadResults(s, true); });
                Menus.Add(m, "Copy for ticket", delegate { CopyForTicket(); });
                Menus.Add(m, "Export results as CSV", delegate { ExportResults(false); });
                Menus.Add(m, "Export results as HTML report", delegate { ExportResults(true); });
                Menus.Add(m, "Export the list of sent messages", delegate { ExportSentList(); });
                Menus.Separator(m);
                Menus.Add(m, "Reuse as a new message", delegate { Reuse(s); });
                Menus.Add(m, "Withdraw…", delegate { Withdraw(s); });
                Menus.Add(m, "Delete from Intune…", delegate { DeleteSent(s); });
                Menus.Add(m, "Clean up expired…", delegate { OpenCleanup(); });
                Menus.Separator(m);
                Menus.Add(m, "Copy remediation ID", delegate { Menus.Copy(s.ScriptId); });
                Menus.Add(m, "Open in Intune", delegate { OpenUrl("https://intune.microsoft.com/#view/Microsoft_Intune_Enrollment/UXAnalyticsScriptMenu/~/overview/id/" + s.ScriptId); });
            };

            receipts.Col("Device", 160, delegate (Receipt r) { return r.DeviceName; }).Fill = true;
            receipts.Col("User", 200, delegate (Receipt r) { return r.User; }).Fill = true;
            receipts.Col("Result", 130, delegate (Receipt r) { return r.ResultText; });
            receipts.Col("Time", 140, delegate (Receipt r) { return Txt.Local(r.TimeUtc); });
            receipts.Col("Output", 360, delegate (Receipt r) { return Txt.Short(r.Output, 300); }).Fill = true;
            receipts.ForeColor = delegate (Receipt r)
            {
                if (r.Result == ResultKind.Failed) return theme.ErrFg;
                if (r.Result == ResultKind.Waiting || r.Result == ResultKind.NotAcknowledged || r.Result == ResultKind.NoUser) return theme.WarnFg;
                if (r.Result == ResultKind.Acknowledged || r.Result == ResultKind.Shown) return theme.OkFg;
                return theme.Text3;
            };
            receipts.MultiSelect = true;
            receipts.EmptyText = "Select a message to see what each device reported.";
            receipts.MenuExtras = delegate (ContextMenuStrip m, Receipt r)
            {
                Menus.Add(m, "Send again to the selected devices", delegate { ResendSelected(); });
                Menus.Add(m, "Copy for ticket", delegate { CopyForTicket(); });
                Menus.Add(m, "Copy output", delegate { Menus.Copy(r.Output); });
            };

            Panel rb = new Panel();
            rb.Dock = DockStyle.Top;
            rb.Height = Dpi.S(48);
            rb.Padding = new Padding(0, Dpi.S(8), 0, Dpi.S(8));
            receiptTitle.Dock = DockStyle.Fill;
            receiptTitle.TextAlign = ContentAlignment.MiddleLeft;
            receiptTitle.AutoEllipsis = true;
            FlowLayoutPanel rbtn = new FlowLayoutPanel();
            rbtn.Dock = DockStyle.Right;
            rbtn.AutoSize = true;
            rbtn.WrapContents = false;
            foreach (FlatButton b in new FlatButton[] { bResults, bResend, bTicket, bExport, bReuse, bWithdraw, bDelete })
            {
                b.Compact = true;
                b.AutoWidth();
                b.Margin = new Padding(Dpi.S(4), 0, 0, 0);
                rbtn.Controls.Add(b);
                themed.Add(b);
            }
            bResults.Click += Safe.Wrap(delegate { if (messages.Current != null) ReadResults(messages.Current, true); });
            bResend.Click += Safe.Wrap(delegate { ResendWaiting(); });
            bTicket.Click += Safe.Wrap(delegate { CopyForTicket(); });
            bExport.Click += Safe.Wrap(delegate { ExportMenu(); });
            bReuse.Click += Safe.Wrap(delegate { if (messages.Current != null) Reuse(messages.Current); });
            bWithdraw.Click += Safe.Wrap(delegate { if (messages.Current != null) Withdraw(messages.Current); });
            bDelete.Click += Safe.Wrap(delegate { if (messages.Current != null) DeleteSent(messages.Current); });
            Tip(bResults, "Read what the devices reported. Done every 30 seconds while this tab is open.");
            Tip(bResend, "Run the message again on devices that have not reported yet");
            Tip(bTicket, "Copy the message and what the devices reported as text for a ticket (Ctrl+Shift+C)");
            Tip(bExport, "Save the results as CSV or an HTML report, or the list of sent messages as CSV");
            Tip(bReuse, "Start a new message with the same text");
            Tip(bWithdraw, "Devices that have not shown it yet do not show it, and the notification is removed where it is still in the notification center");
            Tip(bDelete, "Delete the remediation from Intune");
            rb.Controls.Add(receiptTitle);
            rb.Controls.Add(rbtn);
            bars.Add(rb);
            bars.Add(rbtn);

            Panel lower = new Panel();
            lower.Dock = DockStyle.Fill;
            lower.Controls.Add(Card(receipts.Grid));
            lower.Controls.Add(rb);

            SplitContainer sp = new SplitContainer();
            sp.Dock = DockStyle.Fill;
            sp.Orientation = Orientation.Horizontal;
            sp.SplitterWidth = Dpi.S(6);
            sp.Panel1.Controls.Add(Card(messages.Grid));
            AddCleanupBar(sp.Panel1);
            sp.Panel2.Controls.Add(lower);
            Panel host = new Panel();
            host.Dock = DockStyle.Fill;
            host.Controls.Add(sp);
            bool placed = false;
            host.Resize += delegate
            {
                try
                {
                    if (!placed && host.Height > Dpi.S(300)) { sp.SplitterDistance = Math.Max(Dpi.S(140), host.Height * 2 / 5); placed = true; }
                }
                catch (Exception) { }
            };
            views[TabSent] = host;
            themed.Add(messages);
            themed.Add(receipts);

            resultTimer.Interval = startedDemo ? 5000 : 30000;
            resultTimer.Tick += Safe.Wrap(delegate
            {
                if (tabs.Selected == TabSent && messages.Current != null && !busy && WindowState != FormWindowState.Minimized && Recent(messages.Current)) ReadResults(messages.Current, false);
            });
            resultTimer.Start();
        }

        void ExportMenu()
        {
            ContextMenuStrip m = Menus.New(theme);
            Menus.Add(m, "Export results as CSV", delegate { ExportResults(false); });
            Menus.Add(m, "Export results as HTML report", delegate { ExportResults(true); });
            Menus.Separator(m);
            Menus.Add(m, "Export the list of sent messages", delegate { ExportSentList(); });
            m.Show(bExport, new Point(0, bExport.Height));
        }

        static bool Recent(Sent s)
        {
            return s.Message == null || s.Message.ExpiresUtc > DateTime.UtcNow;
        }

        void BuildActivity()
        {
            Panel ab = new Panel();
            ab.Dock = DockStyle.Top;
            ab.Height = Dpi.S(44);
            ab.Padding = new Padding(0, 0, 0, Dpi.S(8));
            activityTitle.Dock = DockStyle.Fill;
            activityTitle.TextAlign = ContentAlignment.MiddleLeft;
            activityTitle.AutoEllipsis = true;
            activityTitle.Text = "What was created, sent and deleted in this session. Everything is also written to " + ActivityLog.FilePath + ".";
            bActivityLog.Dock = DockStyle.Right;
            bActivityLog.Click += Safe.Wrap(delegate { OpenInLogVice(ActivityLog.FilePath); });
            themed.Add(bActivityLog);
            ab.Controls.Add(activityTitle);
            ab.Controls.Add(bActivityLog);
            bars.Add(ab);
            activity.Col("Time", 150, delegate (Activity a) { return Txt.Local(a.TimeUtc); });
            activity.Col("Tenant", 150, delegate (Activity a) { return a.Tenant; });
            activity.Col("Action", 420, delegate (Activity a) { return a.Action; }).Fill = true;
            activity.Col("Result", 260, delegate (Activity a) { return (a.Ok ? "" : "Failed: ") + a.Result; }).Fill = true;
            activity.Col("By", 160, delegate (Activity a) { return a.User; });
            activity.ForeColor = delegate (Activity a) { return a.Ok ? Color.Empty : theme.ErrFg; };
            activity.EmptyText = "Nothing has been sent in this session.";
            Panel ah = new Panel();
            ah.Dock = DockStyle.Fill;
            ah.Controls.Add(Card(activity.Grid));
            ah.Controls.Add(ab);
            views[TabActivity] = ah;
            themed.Add(activity);
        }

        FlatButton Button(string text, string glyph, EventHandler click)
        {
            FlatButton b = new FlatButton(text, glyph);
            b.Click += Safe.Wrap(click);
            themed.Add(b);
            return b;
        }

        void Tip(Control c, string text)
        {
            tips.SetToolTip(c, text);
        }

        public static void Cue(TextBox box, string text)
        {
            try { SendMessage(box.Handle, 0x1501, (IntPtr)1, text); } catch (Exception) { }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        static Panel Card(Control inner)
        {
            Panel p = new Panel();
            p.Dock = DockStyle.Fill;
            p.Padding = new Padding(1);
            p.Tag = "card";
            inner.Dock = DockStyle.Fill;
            p.Controls.Add(inner);
            return p;
        }

        // ---------- theme ----------

        void CycleTheme()
        {
            string[] order = Palettes.Choices;
            string cur = Theme.SavedName();
            int i = Array.IndexOf(order, cur);
            string next = order[(i + 1) % order.Length];
            Prefs.Set("Theme", next);
            theme = Theme.Named(next);
            ApplyTheme();
            Status("Theme: " + (next == "System" ? "follow Windows (" + theme.Name + ")" : next));
        }

        void ApplyTheme()
        {
            Theme t = theme;
            BackColor = t.Bg;
            ForeColor = t.Text;
            foreach (Control c in new Control[] { header, toolbar, content, statusBar })
            {
                c.BackColor = t.Bg;
                c.ForeColor = t.Text;
            }
            title.ForeColor = t.Text;
            subtitle.ForeColor = t.Text3;
            statusLeft.ForeColor = t.Text3;
            statusRight.ForeColor = t.Text3;
            activityTitle.ForeColor = t.Text2;
            receiptTitle.ForeColor = t.Text2;
            deviceNote.ForeColor = t.Text2;
            foreach (Control v in views) Recolor(v, t);
            foreach (Control c in bars) c.BackColor = t.Bg;
            previewHost.BackColor = t.Card;
            previewTitle.BackColor = t.Card;
            previewTitle.ForeColor = t.Text;
            foreach (Control c in previewHost.Controls) if (!(c is PreviewCard)) Recolor(c, t, t.Card);
            sendNote.ForeColor = t.Text2;
            search.BackColor = t.Field;
            search.ForeColor = t.Text;
            foreach (IThemed x in themed) x.ApplyTheme(t);
            preview.ApplyTheme(CardTheme(t));
            dUntil.CalendarMonthBackground = t.Field;
            BannerColors();
            Draw.TitleBar(Handle, t);
            Invalidate(true);
        }

        // The preview is painted on the card colour.
        static Theme CardTheme(Theme t)
        {
            Theme c = Theme.Named(t.Name);
            c.Bg = t.Card;
            return c;
        }

        void Recolor(Control c, Theme t)
        {
            Recolor(c, t, t.Bg);
        }

        static void Recolor(Control c, Theme t, Color bg)
        {
            if (c is SplitContainer)
            {
                c.BackColor = t.Bg;
                ((SplitContainer)c).Panel1.BackColor = t.Bg;
                ((SplitContainer)c).Panel2.BackColor = t.Bg;
            }
            else if (c is Panel && "card".Equals(c.Tag)) c.BackColor = t.Divider;
            else if (c is ColumnPanel || c is EditorRow || c is SettingRow) return;
            else if (c is Panel || c is FlowLayoutPanel) c.BackColor = bg;
            else if (c is Label) { c.BackColor = bg; }
            foreach (Control k in c.Controls) Recolor(k, t, bg);
        }

        bool bannerError;
        Action bannerAction;

        void Banner(string text, bool error, string button, string glyph, Action action)
        {
            bannerError = error;
            bannerText.Text = text ?? "";
            banner.Visible = !string.IsNullOrEmpty(text);
            bBanner.Visible = button != null;
            if (button != null)
            {
                bBanner.Text = button;
                bBanner.Glyph = glyph;
                bBanner.AutoWidth();
            }
            bannerAction = action;
            BannerColors();
        }

        void BannerAction()
        {
            if (bannerAction != null) bannerAction();
        }

        void BannerColors()
        {
            banner.BackColor = bannerError ? theme.ErrBg : theme.AccentSoft;
            bannerText.ForeColor = theme.Text;
        }

        void ShowView()
        {
            for (int i = 0; i < views.Length; i++) views[i].Visible = i == tabs.Selected;
            views[tabs.Selected].BringToFront();
            if (tabs.Selected == TabCompose) form.Relayout();
            if (tabs.Selected == TabSent && messages.Current != null && !messages.Current.ReceiptsRead) ReadResults(messages.Current, false);
            Remember();
        }

        void Status(string text)
        {
            statusLeft.Text = text;
        }

        // ---------- tenants and sign-in ----------

        void Start()
        {
            form.Relayout();
            startNote = Program.Start.Note;
            if (startedDemo)
            {
                Count("demo");
                StartDemo();
                if (startNote.Length > 0) Status(startNote);
                return;
            }
            tenants = Tenant.Load();
            string last = Prefs.Get("LastTenant", null);
            Tenant pick = tenants.Count > 0 ? tenants[0] : null;
            foreach (Tenant t in tenants) if (t.Key == last) pick = t;
            Use(pick);
            if (startNote.Length > 0 && Api == null) Status(startNote);
            // The first time, with no tenant yet, the start page says what NotifyVice does.
            if (tenants.Count == 0 && Prefs.GetBool("StartPage", true) && !ShellHostStart.Shot) ShowWelcome();
            if (!ShellHostStart.Shot) CountStarts();
        }

        // The usage question is asked once, at the third start, when the start page has not been opened in this run to ask it.
        void CountStarts()
        {
            int starts = Prefs.GetInt("Starts", 0, 0, 1000000) + 1;
            Prefs.Set("Starts", starts.ToString(CultureInfo.InvariantCulture));
            if (starts != 3) return;
            System.Windows.Forms.Timer ask = new System.Windows.Forms.Timer();
            ask.Interval = 3000;
            ask.Tick += Safe.Wrap(delegate
            {
                ask.Stop();
                ask.Dispose();
                if (IsDisposed || WelcomeVisible || startPage != null) return;
                Telemetry.AskOnce(this, theme);
            });
            ask.Start();
        }

        // Adds the demo tenant "Contoso (demo)" next to the tenants and switches to it, for this run. It is not saved.
        // With --demo it is the only tenant.
        void StartDemo()
        {
            Tenant t = null;
            foreach (Tenant x in tenants) if (x.Key == DemoId) t = x;
            if (t == null)
            {
                t = new Tenant();
                t.Name = "Contoso (demo)";
                t.Id = DemoId;
                t.Sender = "Contoso IT";
            }
            if (startedDemo) tenants = new List<Tenant> { t };
            else if (!tenants.Contains(t)) tenants.Add(t);
            if (!sessions.ContainsKey(t.Key)) sessions[t.Key] = new DemoTenant();
            Use(t);
        }

        // The tenants that are saved, without the demo tenant.
        int RealTenantCount()
        {
            int n = 0;
            foreach (Tenant t in tenants) if (t.Key != DemoId) n++;
            return n;
        }

        ITenantApi Api
        {
            get
            {
                ITenantApi a;
                return tenant != null && sessions.TryGetValue(tenant.Key, out a) ? a : null;
            }
        }

        void Use(Tenant t)
        {
            tenant = t;
            resultTimer.Interval = startedDemo || demo ? 5000 : 30000;
            StopRetry();
            lastRead = null;
            allDevices = null;
            sent = new List<Sent>();
            targetGroups.Clear();
            devices.SetRows(new List<Device>());
            messages.SetRows(new List<Sent>());
            receipts.SetRows(new List<Receipt>());
            if (t != null && !demo) Prefs.Set("LastTenant", t.Key);
            if (t != null && tSender.Text.Trim().Length == 0) tSender.Text = t.Sender;
            bTenant.Text = t == null ? "Tenant" : t.Label;
            bTenant.AutoWidth();
            UpdateHeader();
            if (t == null)
            {
                Banner("Add a tenant to send messages. You can already write a message and test it on this PC.", false, "Add tenant", Glyphs3.Add, delegate { AddTenant(); });
                Status("No tenant yet.");
                FirstRead();
            }
            else if (Api == null)
            {
                Banner("Sign in to " + t.Label + " to see its devices and send messages.", false, "Sign in", Glyphs.Shield, delegate { SignIn(); });
                Status("Not signed in to " + t.Label + ".");
                FirstRead();
            }
            else
            {
                Banner(null, false, null, null, null);
                Reload();
            }
            ComposeChanged();
            RefreshWelcome();
        }

        // After the first read, or when there is nothing to read: the tab of the last run comes back, once.
        void FirstRead()
        {
            if (firstRead) return;
            firstRead = true;
            if (!ShellHostStart.Shot && !WelcomeVisible) RestoreLastTab();
        }

        void UpdateHeader()
        {
            ITenantApi a = Api;
            if (tenant == null) subtitle.Text = "No tenant";
            else if (a == null) subtitle.Text = tenant.Label + " · not signed in";
            else subtitle.Text = a.Label + " · " + a.Account + (allDevices != null ? " · " + Txt.Plural(allDevices.Count, "Windows device", "Windows devices") : "");
            Text = "NotifyVice" + (tenant != null ? " - " + tenant.Label : "");
        }

        void SignIn()
        {
            if (tenant == null) { AddTenant(); return; }
            using (SignInDialog d = new SignInDialog(theme, tenant))
            {
                if (d.ShowDialog(this) != DialogResult.OK || d.Api == null)
                {
                    Status("Not signed in.");
                    return;
                }
                sessions[tenant.Key] = d.Api;
                ScrubNames.AddApi(d.Api);
                CountFact(UsageFacts.SignIn(d.MethodUsed));
            }
            Use(tenant);
        }

        void TenantMenu()
        {
            ContextMenuStrip m = Menus.New(theme);
            foreach (Tenant t in tenants)
            {
                Tenant x = t;
                ToolStripMenuItem item = Menus.Add(m, x.Label + (sessions.ContainsKey(x.Key) ? "  (signed in)" : ""), delegate { Use(x); });
                item.Checked = tenant != null && x.Key == tenant.Key;
            }
            if (tenants.Count > 0) Menus.Separator(m);
            if (tenant != null && !demo)
            {
                if (Api == null) Menus.Add(m, "Sign in to " + tenant.Label + "…", delegate { SignIn(); });
                else Menus.Add(m, "Sign out of " + tenant.Label, delegate
                {
                    sessions.Remove(tenant.Key);
                    Use(tenant);
                    Status("Signed out of " + tenant.Label + ".");
                });
            }
            if (!demo) Menus.Add(m, "Add tenant…", delegate { AddTenant(); });
            if (!demo) Menus.Add(m, "Manage tenants…", delegate { ManageTenants(); });
            m.Show(bTenant, new Point(0, bTenant.Height));
        }

        void ManageTenants()
        {
            using (TenantsDialog d = new TenantsDialog(theme))
            {
                d.ShowDialog(this);
                if (d.Added != null) { AdoptTenant(d.Added); return; }
                if (!d.Changed) return;
            }
            int before = RealTenantCount();
            Tenant demoEntry = null;
            foreach (Tenant x in tenants) if (x.Key == DemoId) demoEntry = x;
            tenants = Tenant.Load();
            if (tenants.Count > before) Count("tenant_add");
            // The demo tenant is not saved, so it is added again when it was there.
            if (demoEntry != null && !startedDemo) tenants.Add(demoEntry);
            Tenant keep = null;
            foreach (Tenant t in tenants) if (tenant != null && t.Key == tenant.Key) keep = t;
            if (keep == null && tenants.Count > 0) keep = tenants[tenants.Count - 1];
            Use(keep);
        }

        // ---------- reading ----------

        void Reload()
        {
            ITenantApi api = Api;
            if (api == null || busy) return;
            busy = true;
            busyBar.Running = true;
            bRefresh.Enabled = false;
            ScrubNames.AddApi(api);
            ScrubNames.AddTenant(tenant);
            Status("Reading devices and sent messages from " + api.Label + "…");
            string key = tenant.Key;
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<Device> devs = null;
                List<Sent> hist = null;
                Exception err = null;
                try
                {
                    devs = api.Devices(closing);
                    hist = api.History(closing);
                }
                catch (Exception ex) { err = ex; }
                Ui(delegate
                {
                    busy = false;
                    RunPendingCleanup();
                    busyBar.Running = false;
                    bRefresh.Enabled = true;
                    if (tenant == null || tenant.Key != key) return;
                    if (err != null)
                    {
                        if (ConnectionLost.IsLost(err))
                        {
                            // What is shown stays. The banner offers Retry, and the window tries again every 10 seconds.
                            LostBanner();
                            Status("No connection to " + api.Label + ".");
                            FirstRead();
                            return;
                        }
                        StopRetry();
                        Problem("Could not read " + api.Label + ": " + err.Message);
                        Banner("Could not read " + api.Label + ": " + err.Message, true, "Sign in again", Glyphs.Shield, delegate { sessions.Remove(key); SignIn(); });
                        Status("Reading failed.");
                        FirstRead();
                        return;
                    }
                    StopRetry();
                    lastRead = DateTime.Now;
                    ScrubNames.AddDevices(devs);
                    ScrubNames.AddSent(hist);
                    Banner(null, false, null, null, null);
                    allDevices = devs;
                    BindDevices();
                    BindSent(hist, null);
                    UpdateHeader();
                    ComposeChanged();
                    Status(Txt.Plural(devs.Count, "Windows device", "Windows devices") + " and " + Txt.Plural(hist.Count, "sent message", "sent messages") + " in " + api.Label + "." + (startNote.Length > 0 ? " " + startNote : ""));
                    startNote = "";
                    AutoCleanup(hist);
                    FirstRead();
                });
            });
        }

        // The banner of a lost connection. The lists keep what was read before.
        void LostBanner()
        {
            lost = true;
            Banner(ConnectionLost.Banner(lastRead), false, "Retry", Glyphs.Refresh, delegate { Reload(); });
            retryTimer.Start();
        }

        // A good read, or another kind of answer: the lost connection banner is no longer true.
        void StopRetry()
        {
            retryTimer.Stop();
            if (!lost) return;
            lost = false;
            Banner(null, false, null, null, null);
        }

        // At most one automatic try every 10 seconds, and only while a page that shows what was read is open.
        void RetryTick()
        {
            if (!lost || busy || Api == null || WindowState == FormWindowState.Minimized) return;
            bool shown = tabs.Selected == TabDevices || tabs.Selected == TabSent || shellHomeShown;
            if (!shown || WelcomeVisible) return;
            Reload();
        }

        void BindDevices()
        {
            if (allDevices == null) return;
            string q = search.Text.Trim();
            List<Device> list = new List<Device>();
            foreach (Device d in allDevices) if (q.Length == 0 || Has(d.Name, q) || Has(d.User, q) || Has(d.UserName, q) || Has(d.Model, q) || Has(d.OsVersion, q)) list.Add(d);
            List<Device> keep = devices.SelectedItems;
            devices.EmptyText = allDevices.Count == 0 ? "Intune has no Windows devices in this tenant." : "No devices match the search.";
            devices.SetRows(list);
            foreach (Device d in keep) if (list.Contains(d)) devices.Grid.Rows[list.IndexOf(d)].Selected = true;
            tabs.SetText(TabDevices, list.Count == allDevices.Count ? "Devices (" + list.Count + ")" : "Devices (" + list.Count + " of " + allDevices.Count + ")");
            DevicesSelected();
        }

        static bool Has(string s, string q)
        {
            return s != null && s.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        void DevicesSelected()
        {
            int n = devices.SelectedItems.Count;
            bSendSelected.Enabled = n > 0;
            bSendSelected.Text = n > 1 ? "Send to " + n + " devices" : "Send to selected";
            bSendSelected.AutoWidth();
            if (bSendSelected.Parent != null) bSendSelected.Parent.Width = bSendSelected.Width;
            int stale = 0;
            if (allDevices != null) foreach (Device d in allDevices) if (Stale(d)) stale++;
            deviceNote.Text = n > 0 ? Txt.Plural(n, "device", "devices") + " selected. Ctrl+click or Shift+click to select more." :
                allDevices == null ? "" : "Select devices to send a message to them." + (stale > 0 ? " Grey devices have not checked in for a week." : "");
            if (sTarget.Selected == 2) ComposeChanged();
        }

        void UseSelectedDevices()
        {
            if (devices.SelectedItems.Count == 0)
            {
                Status("Select one or more devices first.");
                return;
            }
            sTarget.Selected = 2;
            ComposeChanged();
            tabs.Selected = TabCompose;
            if (tTitle.Text.Trim().Length == 0) tTitle.Focus();
        }

        void BindSent(List<Sent> hist, string select)
        {
            binding = true;
            try { BindSentRows(hist, select); }
            finally { binding = false; }
            RefreshWelcome();
        }

        void BindSentRows(List<Sent> hist, string select)
        {
            Sent cur = messages.Current;
            string want = select ?? (cur != null ? cur.ScriptId : null);
            // Keep results already read.
            Dictionary<string, Sent> old = new Dictionary<string, Sent>();
            foreach (Sent s in sent) old[s.ScriptId] = s;
            foreach (Sent s in hist)
            {
                Sent o;
                if (old.TryGetValue(s.ScriptId, out o) && o.ReceiptsRead && !ReferenceEquals(o, s))
                {
                    s.Receipts.Clear();
                    s.Receipts.AddRange(o.Receipts);
                    s.ReceiptsRead = true;
                    if (o.Message != null && s.Message != null && o.Message.Body.Length > 0) s.Message = o.Message;
                }
                SentStore.Record rec = demo ? null : SentStore.Load(tenant.Key, s.ScriptId);
                if (rec != null && rec.Message != null) s.Message = rec.Message;
            }
            // Messages the clean-up deleted from Intune stay in the list, from the copy on this PC.
            List<string> inIntune = new List<string>();
            foreach (Sent s in hist) inIntune.Add(s.ScriptId);
            List<Sent> shown = new List<Sent>(hist);
            if (demo)
            {
                // The made-up tenant keeps nothing on this PC, so its deleted messages are kept in memory.
                foreach (Sent a in demoArchive) if (!inIntune.Contains(a.ScriptId)) shown.Add(a);
            }
            else shown.AddRange(SentStore.LoadDeleted(tenant.Key, inIntune));
            shown.Sort(delegate (Sent a, Sent b) { return Nullable.Compare(b.CreatedUtc, a.CreatedUtc); });
            sent = shown;
            messages.SetRows(new List<Sent>(sent));
            tabs.SetText(TabSent, "Sent (" + sent.Count + ")");
            foreach (Sent s in sent) if (s.ScriptId == want) { messages.Select(s); break; }
            MessageSelected(false);
        }

        void MessageSelected(bool read)
        {
            Sent s = messages.Current;
            bool on = s != null && !busy;
            bool kept = s != null && s.Deleted;
            foreach (FlatButton b in new FlatButton[] { bResults, bReuse, bWithdraw, bDelete }) b.Enabled = on && !(kept && b != bReuse && b != bDelete);
            bTicket.Enabled = s != null;
            bExport.Enabled = s != null || sent.Count > 0;
            bResend.Enabled = on && !kept && s.ReceiptsRead && s.Count(ResultKind.Waiting) > 0;
            SentButtons(s);
            RefreshCleanup();
            if (s == null)
            {
                receiptTitle.Text = sent.Count == 0 ? "" : "Select a message.";
                receipts.SetRows(new List<Receipt>());
                return;
            }
            ShowReceipts(s);
            if (read && !s.ReceiptsRead && tabs.Selected == TabSent) ReadResults(s, false);
            if (read && !binding && tabs.Selected == TabSent) Remember();
        }

        void ShowReceipts(Sent s)
        {
            receipts.EmptyText = s.ReceiptsRead ? "No device has reported yet. A device that is on shows the message within minutes; devices that check in later report then." : "Reading results…";
            receipts.SetRows(new List<Receipt>(s.Receipts));
            if (!s.ReceiptsRead) receiptTitle.Text = s.Title;
            else
            {
                int read = s.Count(ResultKind.Acknowledged), not = s.Count(ResultKind.NotAcknowledged), waiting = s.Count(ResultKind.Waiting), failed = s.Count(ResultKind.Failed), nouser = s.Count(ResultKind.NoUser);
                List<string> parts = new List<string>();
                parts.Add(s.ReachedCount + " shown");
                if (s.Message != null && s.Message.Display == Display.Window) parts.Add(read + " confirmed" + (not > 0 ? ", " + not + " not confirmed" : ""));
                if (waiting > 0) parts.Add(waiting + " waiting");
                if (nouser > 0) parts.Add(nouser + " with nobody signed in");
                if (failed > 0) parts.Add(failed + " failed");
                receiptTitle.Text = Txt.Short(s.Title, 60) + ":  " + string.Join(", ", parts.ToArray());
            }
            bResend.Enabled = !busy && !s.Deleted && s.ReceiptsRead && (s.Count(ResultKind.Waiting) + s.Count(ResultKind.NoUser)) > 0;
        }

        void ReadResults(Sent s, bool say)
        {
            ITenantApi api = Api;
            if (api == null || busy || s.Deleted) return;
            busy = true;
            busyBar.Running = true;
            if (say) Count("results_read");
            if (say) Status("Reading results of \"" + Txt.Short(s.Title, 60) + "\"…");
            string key = tenant.Key;
            bool isDemo = demo;
            ThreadPool.QueueUserWorkItem(delegate
            {
                Exception err = null;
                try { Engine.ReadReceipts(api, key, s, closing, isDemo); }
                catch (Exception ex) { err = ex; }
                Ui(delegate
                {
                    busy = false;
                    RunPendingCleanup();
                    busyBar.Running = false;
                    if (tenant == null || tenant.Key != key) return;
                    if (err != null)
                    {
                        if (ConnectionLost.IsLost(err))
                        {
                            LostBanner();
                            Status("No connection to " + api.Label + ".");
                            return;
                        }
                        Problem("Results could not be read: " + err.Message);
                        Status("Results could not be read: " + err.Message);
                        return;
                    }
                    lastRead = DateTime.Now;
                    StopRetry();
                    messages.Grid.Invalidate();
                    if (messages.Current == s) ShowReceipts(s);
                    MessageSelected(false);
                    if (say) Status("Results read at " + DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + ". They are read again every " + (resultTimer.Interval / 1000) + " seconds while this tab is open.");
                });
            });
        }

        // ---------- compose ----------

        void NewMessage(Message from)
        {
            Message m = from ?? new Message();
            tTitle.Text = from != null ? m.Title : "";
            tBody.Text = from != null ? m.Body.Replace("\r\n", "\n").Replace("\n", "\r\n") : "";
            tSender.Text = from != null && m.Sender.Length > 0 ? m.Sender : tenant != null ? tenant.Sender : "";
            tLinkText.Text = from != null ? m.LinkText : "";
            tLinkUrl.Text = from != null ? m.LinkUrl : "";
            sSeverity.Selected = (int)m.Severity;
            sDisplay.Selected = (int)m.Display;
            nWait.Value = Math.Max(1, Math.Min(50, m.WaitMinutes));
            if (from != null && (from.Icon != null || from.Banner != null || from.BrandName.Length > 0))
            {
                Brand b = new Brand();
                b.Name = from.BrandName.Length > 0 ? from.BrandName : "As sent";
                b.Sender = from.Sender;
                b.Icon = from.Icon;
                b.Banner = from.Banner;
                UseBrand(b, false);
            }
            else if (from == null) UseBrand(FindBrand(Prefs.Get("Brand", null)), false);
            int si = Array.IndexOf(Styles, from != null ? m.Style : Prefs.Get("WindowStyle", "system"));
            sStyle.Selected = si < 0 ? 0 : si;
            DateTime until = DateTime.Now.AddHours(Prefs.GetInt("ExpiryHours", 24, 1, 24 * 30));
            dUntil.Value = new DateTime(until.Year, until.Month, until.Day, until.Hour, until.Minute < 30 ? 0 : 30, 0).AddMinutes(30);
            ComposeChanged();
            if (IsHandleCreated) tTitle.Focus();
        }

        Message ReadMessage()
        {
            Message m = new Message();
            m.Title = tTitle.Text;
            m.Body = tBody.Text;
            m.Sender = tSender.Text;
            m.LinkText = tLinkText.Text;
            m.LinkUrl = tLinkUrl.Text;
            m.Severity = (Severity)sSeverity.Selected;
            m.Display = (Display)sDisplay.Selected;
            m.WaitMinutes = (int)nWait.Value;
            m.Style = Styles[sStyle.Selected];
            if (brand != null)
            {
                m.BrandName = brand.Name;
                m.Icon = brand.Icon;
                m.Banner = brand.Banner;
            }
            m.ExpiresUtc = dUntil.Value.ToUniversalTime();
            return m;
        }

        Target ReadTarget()
        {
            Target t = new Target();
            t.Kind = (TargetKind)sTarget.Selected;
            t.Groups.AddRange(targetGroups);
            t.Devices.AddRange(devices.SelectedItems);
            return t;
        }

        void ComposeChanged()
        {
            form.SetShown(rWait, sDisplay.Selected == (int)Display.Window);
            form.SetShown(rStyle, sDisplay.Selected == (int)Display.Window);
            TargetKind k = (TargetKind)sTarget.Selected;
            if (k == TargetKind.Devices && sWhen.Selected != 0) sWhen.Selected = 0;
            sWhen.Enabled = k != TargetKind.Devices;
            Control acc = null;
            switch (k)
            {
                case TargetKind.AllDevices:
                    rTarget.Glyph = Glyphs3.Globe;
                    rTarget.Title = "All Windows devices";
                    rTarget.Desc = allDevices != null ? Txt.Plural(allDevices.Count, "Windows device", "Windows devices") + " that Intune manages in " + (Api != null ? Api.Label : "the tenant") + "." : "Every Windows device that Intune manages in the tenant.";
                    break;
                case TargetKind.Groups:
                    rTarget.Glyph = Glyphs3.People;
                    rTarget.Title = targetGroups.Count == 0 ? "No groups chosen" : Txt.Plural(targetGroups.Count, "group", "groups");
                    List<string> names = new List<string>();
                    foreach (Group g in targetGroups) names.Add(g.Name);
                    rTarget.Desc = targetGroups.Count == 0 ? "Choose Entra groups of devices or users. A user group reaches the Windows devices where the users are the primary user." : string.Join(", ", names.ToArray());
                    acc = bGroups;
                    break;
                default:
                    rTarget.Glyph = Glyphs2.Device;
                    List<Device> sel = devices.SelectedItems;
                    rTarget.Title = sel.Count == 0 ? "No devices selected" : Txt.Plural(sel.Count, "device", "devices") + " selected";
                    List<string> dn = new List<string>();
                    for (int i = 0; i < sel.Count && i < 12; i++) dn.Add(sel[i].Name);
                    rTarget.Desc = sel.Count == 0 ? "Select devices on the Devices tab." : string.Join(", ", dn.ToArray()) + (sel.Count > 12 ? " and " + (sel.Count - 12) + " more" : "");
                    acc = bPickDevices;
                    break;
            }
            SetAccessory(rTarget, acc);
            rWhen.Desc = k == TargetKind.Devices ? "Messages to selected devices are sent now: NotifyVice runs the remediation on each device, and devices that are on show it within minutes." :
                sWhen.Selected == 0 ? "Runs on each device now, and devices that are on show it within minutes." + (Prefs.GetBool("AlsoAssign", true) ? " It is also assigned to run once, so devices that are off show it when they check in." : "") :
                "Assigned to run once. Devices show it when they next check in for remediations, which can take up to about 8 hours.";
            form.Relayout();
            UpdatePreview();
        }

        static void SetAccessory(SettingRow row, Control acc)
        {
            if (row.Accessory == acc) return;
            if (row.Accessory != null) row.Controls.Remove(row.Accessory);
            row.Accessory = acc;
            if (acc != null) row.Controls.Add(acc);
            row.PerformLayout();
            row.Invalidate();
        }

        void UpdatePreview()
        {
            Message m = ReadMessage();
            preview.Message = m;
            preview.SetImages(m.Icon, m.Banner);
            preview.Invalidate();
            List<string> problems = m.Problems();
            Target t = ReadTarget();
            if (tenant == null) sendNote.Text = problems.Count > 0 ? problems[0] : "Test it on this PC. Add a tenant to send it.";
            else if (Api == null) sendNote.Text = problems.Count > 0 ? problems[0] : "Test it on this PC. Sign in to " + tenant.Label + " to send it.";
            else if (problems.Count > 0) sendNote.Text = problems[0];
            else if (t.IsEmpty) sendNote.Text = t.Kind == TargetKind.Groups ? "Choose one or more groups." : "Select devices on the Devices tab.";
            else sendNote.Text = "To " + t.Describe() + " in " + Api.Label + (sWhen.Selected == 1 && t.Kind != TargetKind.Devices ? ", at next check-in." : ", now.");
            sendNote.ForeColor = Api != null && problems.Count == 0 && !t.IsEmpty ? theme.Text2 : theme.Text3;
            bSend.Enabled = !busy;
            bTest.Enabled = !testing;
        }

        Brand FindBrand(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            foreach (Brand b in Brand.LoadAll(Brand.Root)) if (string.Equals(b.Name, name, StringComparison.OrdinalIgnoreCase)) return b;
            return null;
        }

        void UseBrand(Brand b, bool remember)
        {
            brand = b;
            if (remember) Prefs.Set("Brand", b != null ? b.Name : null);
            if (remember && b != null) Count("brand_used");
            if (b != null && b.Sender.Length > 0) tSender.Text = b.Sender;
            bBrand.Text = b != null ? b.Name : "No branding";
            bBrand.AutoWidth();
            ButtonStrip strip = bBrand.Parent as ButtonStrip;
            if (strip != null)
            {
                // Not Fit(): it skips controls that are not visible yet, which is all of them before the window shows.
                bBrand.Location = new Point(0, 0);
                bBrands.Location = new Point(bBrand.Width + Dpi.S(8), 0);
                strip.Size = new Size(bBrands.Right, Math.Max(bBrand.Height, bBrands.Height));
            }
            rBrand.Desc = b == null ? "Pick a brand to add the team's icon and banner. Make brands with Manage brands." : b.Describe() + ".";
            rBrand.PerformLayout();
            form.Relayout();
            UpdatePreview();
        }

        void BrandMenu()
        {
            ContextMenuStrip m = Menus.New(theme);
            ToolStripMenuItem none = Menus.Add(m, "No branding", delegate { UseBrand(null, true); });
            none.Checked = brand == null;
            List<Brand> list = Brand.LoadAll(Brand.Root);
            if (list.Count > 0) Menus.Separator(m);
            foreach (Brand b in list)
            {
                Brand x = b;
                ToolStripMenuItem item = Menus.Add(m, x.Name, delegate { UseBrand(x, true); });
                item.Checked = brand != null && string.Equals(brand.Name, x.Name, StringComparison.OrdinalIgnoreCase);
            }
            Menus.Separator(m);
            Menus.Add(m, "Manage brands…", delegate { ManageBrands(); });
            m.Show(bBrand, new Point(0, bBrand.Height));
        }

        void ManageBrands()
        {
            Count("brand_edit");
            using (BrandsDialog d = new BrandsDialog(theme))
            {
                d.ShowDialog(this);
                if (!d.Changed) return;
            }
            UseBrand(brand != null ? FindBrand(brand.Name) : null, false);
        }

        bool testing;

        void TestHere()
        {
            if (testing) return;
            Message m = ReadMessage();
            List<string> problems = m.Problems();
            if (problems.Count > 0)
            {
                MessageBox.Show(this, string.Join("\n", problems.ToArray()), "NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Count("test_here");
            testing = true;
            bTest.Enabled = false;
            Status(m.Display == Display.Window ? "Showing the window on this PC. Press the button in it, or wait " + m.WaitMinutes + " minutes…" : "Showing the notification on this PC…");
            ThreadPool.QueueUserWorkItem(delegate
            {
                Receipt r = null;
                Exception err = null;
                try { r = LocalTest.Run(m); }
                catch (Exception ex) { err = ex; }
                Ui(delegate
                {
                    testing = false;
                    bTest.Enabled = true;
                    if (err != null) Status("The test did not run: " + err.Message);
                    else if (r.Result == ResultKind.Failed) Status("The test failed on this PC: " + Txt.Short(r.Output, 300));
                    else Status("Test on this PC: " + r.ResultText + ". The device would report: " + Txt.Short(r.Output, 200));
                });
            });
        }

        void ChooseGroups()
        {
            ITenantApi api = Api;
            if (api == null)
            {
                Status("Sign in first.");
                return;
            }
            using (GroupDialog d = new GroupDialog(theme, api, targetGroups))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                targetGroups.Clear();
                targetGroups.AddRange(d.Chosen);
            }
            ComposeChanged();
        }

        void Send()
        {
            if (busy) return;
            ITenantApi api = Api;
            if (api == null)
            {
                if (tenant == null) AddTenant();
                else SignIn();
                return;
            }
            Message m = ReadMessage();
            List<string> problems = m.Problems();
            if (problems.Count > 0)
            {
                tabs.Selected = TabCompose;
                MessageBox.Show(this, string.Join("\n", problems.ToArray()), "NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Target t = ReadTarget();
            if (t.IsEmpty)
            {
                if (t.Kind == TargetKind.Groups) ChooseGroups();
                else
                {
                    tabs.Selected = TabDevices;
                    Status("Select the devices to send to.");
                }
                return;
            }
            Delivery d = t.Kind == TargetKind.Devices || sWhen.Selected == 0 ? Delivery.Now : Delivery.NextCheckIn;
            bool alsoAssign = d == Delivery.Now && t.Kind != TargetKind.Devices && Prefs.GetBool("AlsoAssign", true);
            int count = t.Kind == TargetKind.Devices ? t.Devices.Count : t.Kind == TargetKind.AllDevices && allDevices != null && d == Delivery.Now ? allDevices.Count : -1;
            using (ConfirmDialog c = new ConfirmDialog(theme, api.Label, m, t, d, alsoAssign, count))
            {
                if (c.ShowDialog(this) != DialogResult.OK)
                {
                    Status("Not sent.");
                    return;
                }
            }
            busy = true;
            busyBar.Running = true;
            bSend.Enabled = false;
            Status("Sending…");
            string key = tenant.Key;
            List<Device> all = allDevices ?? new List<Device>();
            ThreadPool.QueueUserWorkItem(delegate
            {
                SendResult res = null;
                Exception err = null;
                try
                {
                    if (t.Kind != TargetKind.Devices && d == Delivery.Now && all.Count == 0) all = api.Devices(closing);
                    res = Engine.Send(api, key, m, t, d, alsoAssign, all, delegate (string s) { Ui(delegate { Status(s); }); }, closing);
                }
                catch (Exception ex) { err = ex; }
                Ui(delegate
                {
                    busy = false;
                    RunPendingCleanup();
                    busyBar.Running = false;
                    bSend.Enabled = true;
                    if (err != null)
                    {
                        Problem("Not sent: " + err.Message);
                        Status("Not sent: " + err.Message);
                        MessageBox.Show(this, "The message was not sent.\n\n" + err.Message, "NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    Count(d == Delivery.Now ? "send_now" : "send_checkin");
                    CountFact(UsageFacts.Target(t.Kind == TargetKind.AllDevices ? "all" : t.Kind == TargetKind.Groups ? "groups" : "devices"));
                    CountFact(UsageFacts.Display(m.Display == Display.Window ? "window" : "notification"));
                    CountFact(UsageFacts.Severity(m.Severity.ToString()));
                    string done;
                    if (d == Delivery.NextCheckIn) done = "Assigned to " + t.Describe() + ". Devices show it when they check in.";
                    else done = "Sent to " + Txt.Plural(res.Pushed, "device", "devices") + (res.Failed.Count > 0 ? ", " + res.Failed.Count + " failed" : "") + (res.Assigned ? ", and assigned for devices that are off" : "") + ".";
                    if (res.Notes.Count > 0) done += " " + string.Join(" ", res.Notes.ToArray());
                    Status(done + " Results show on the Sent tab.");
                    if (res.Failed.Count > 0)
                    {
                        StringBuilder b = new StringBuilder();
                        int shown = 0;
                        foreach (KeyValuePair<string, string> kv in res.Failed)
                        {
                            if (shown++ >= 10) { b.Append("…\n"); break; }
                            string name = kv.Key;
                            foreach (Device x in all) if (x.Id == kv.Key) name = x.Name;
                            foreach (Device x in t.Devices) if (x.Id == kv.Key) name = x.Name;
                            b.Append(name).Append(": ").Append(kv.Value).Append('\n');
                        }
                        MessageBox.Show(this, Txt.Plural(res.Failed.Count, "device", "devices") + " could not be sent the message:\n\n" + b, "NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    tabs.Selected = TabSent;
                    ReloadSent(res.ScriptId);
                });
            });
        }

        void ReloadSent(string select)
        {
            ITenantApi api = Api;
            if (api == null) return;
            string key = tenant.Key;
            busy = true;
            busyBar.Running = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<Sent> hist = null;
                Exception err = null;
                try { hist = api.History(closing); }
                catch (Exception ex) { err = ex; }
                Ui(delegate
                {
                    busy = false;
                    RunPendingCleanup();
                    busyBar.Running = false;
                    if (tenant == null || tenant.Key != key) return;
                    if (err != null) { Status("Sent messages could not be read: " + err.Message); return; }
                    BindSent(hist, select);
                    if (messages.Current != null) ReadResults(messages.Current, false);
                });
            });
        }

        void Reuse(Sent s)
        {
            SentStore.Record rec = tenant != null ? SentStore.Load(tenant.Key, s.ScriptId) : null;
            Message m = rec != null && rec.Message != null ? rec.Message : s.Message;
            if (m == null)
            {
                Status("The text of this message is not on this computer.");
                return;
            }
            NewMessage(m.Copy());
            Count("reuse");
            tabs.Selected = TabCompose;
            Status(m.Body.Length == 0 ? "Only the title is known for this message, as it was sent from another computer. Write the text again." : "Copied into a new message. Check the date in Show until.");
        }

        void ResendWaiting()
        {
            Sent s = messages.Current;
            if (s == null) return;
            List<Device> list = new List<Device>();
            foreach (Receipt r in s.Receipts)
            {
                if (r.Result != ResultKind.Waiting && r.Result != ResultKind.NoUser) continue;
                Device d = new Device();
                d.Id = r.DeviceId;
                d.Name = r.DeviceName;
                list.Add(d);
            }
            Resend(s, list, "resend_waiting");
        }

        void ResendSelected()
        {
            Sent s = messages.Current;
            if (s == null) return;
            List<Device> list = new List<Device>();
            foreach (Receipt r in receipts.SelectedItems)
            {
                Device d = new Device();
                d.Id = r.DeviceId;
                d.Name = r.DeviceName;
                list.Add(d);
            }
            Resend(s, list, "resend_selected");
        }

        void Resend(Sent s, List<Device> list, string counter)
        {
            ITenantApi api = Api;
            if (api == null || busy || list.Count == 0 || s.Deleted) return;
            if (s.Message != null && s.Message.ExpiresUtc < DateTime.UtcNow)
            {
                Status("This message has expired, so devices would not show it. Reuse it as a new message instead.");
                return;
            }
            if (MessageBox.Show(this, "Run \"" + Txt.Short(s.Title, 80) + "\" again on " + Txt.Plural(list.Count, "device", "devices") + "?\n\nUsers who already saw it do not see it again.", "NotifyVice", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            Count(counter);
            busy = true;
            busyBar.Running = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                Dictionary<string, string> failed = null;
                Exception err = null;
                try { failed = Engine.Resend(api, s, list, delegate (string t) { Ui(delegate { Status(t); }); }, closing); }
                catch (Exception ex) { err = ex; }
                Ui(delegate
                {
                    busy = false;
                    RunPendingCleanup();
                    busyBar.Running = false;
                    if (err != null) Status("Not sent: " + err.Message);
                    else Status("Sent again to " + Txt.Plural(list.Count - failed.Count, "device", "devices") + (failed.Count > 0 ? ", " + failed.Count + " failed" : "") + ".");
                    MessageSelected(false);
                });
            });
        }

        void Withdraw(Sent s)
        {
            ITenantApi api = Api;
            if (api == null || busy || s.Deleted) return;
            if (MessageBox.Show(this, "Withdraw \"" + Txt.Short(s.Title, 80) + "\"?\n\nDevices that have not shown it yet do not show it. Where the notification is still in the notification center, it is removed the next time the device runs it. The remediation stays in Intune, so the results are kept.", "NotifyVice", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            Count("withdraw");
            Background("Withdrawing…", delegate { Engine.Withdraw(api, s); }, delegate
            {
                Status("Withdrawn.");
                ReadResults(s, false);
            });
        }

        void DeleteSent(Sent s)
        {
            if (s.Deleted) { RemoveFromList(s); return; }
            ITenantApi api = Api;
            if (api == null || busy) return;
            bool isDemo = demo;
            string text = isDemo
                ? "Delete \"" + Txt.Short(s.Title, 80) + "\" from the made-up tenant?\n\nNothing else is changed."
                : "Delete \"" + Txt.Short(s.Title, 80) + "\" from Intune?\n\nNotifyVice reads the results a last time and keeps them on this PC. The message stays in the Sent list, greyed. Devices that have not run it yet do not show the message. A deletion in Intune cannot be undone.";
            if (MessageBox.Show(this, text, "NotifyVice", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK) return;
            Count("delete");
            string key = tenant.Key;
            bool marked = true;
            Background("Deleting…", delegate { marked = Engine.Delete(api, key, s, isDemo); }, delegate
            {
                List<Sent> still = new List<Sent>();
                foreach (Sent x in sent) if (!x.Deleted && x != s) still.Add(x);
                if (isDemo) BindSent(still, null);
                else BindSent(still, marked ? s.ScriptId : null);
                Status(isDemo ? "Deleted." : marked ? "Deleted from Intune. The results are kept on this PC." : "Deleted from Intune, but the results could not be marked as deleted on this PC.");
            });
        }

        void Background(string say, Action work, Action done)
        {
            busy = true;
            busyBar.Running = true;
            Status(say);
            ThreadPool.QueueUserWorkItem(delegate
            {
                Exception err = null;
                try { work(); }
                catch (Exception ex) { err = ex; }
                Ui(delegate
                {
                    busy = false;
                    RunPendingCleanup();
                    busyBar.Running = false;
                    if (err != null) Status("That did not work: " + err.Message);
                    else done();
                });
            });
        }

        void OnLogged(Activity a)
        {
            Ui(delegate
            {
                activities.Insert(0, a);
                activity.SetRows(new List<Activity>(activities));
                tabs.SetText(TabActivity, "Activity (" + activities.Count + ")");
            });
        }

        void Ui(MethodInvoker a)
        {
            try
            {
                if (IsDisposed || closing.WaitOne(0)) return;
                BeginInvoke((MethodInvoker)delegate
                {
                    try { a(); }
                    catch (Exception ex) { Safe.Report(ex); }
                });
            }
            catch (Exception) { }
        }

        // ---------- LogVice and links ----------

        void OpenInLogVice(string path)
        {
            string exe = LogViceLink.Find();
            if (exe == null)
            {
                DialogResult r = MessageBox.Show(this, "LogVice was not found on this computer. Do you want to locate LogVice.exe?\n\nChoose No to open the log with the program Windows uses for .log files.", "NotifyVice", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (r == DialogResult.Cancel) return;
                if (r == DialogResult.No)
                {
                    OpenPath(path);
                    return;
                }
                using (OpenFileDialog d = new OpenFileDialog())
                {
                    d.Filter = "LogVice|LogVice.exe|Programs|*.exe";
                    d.Title = "Locate LogVice";
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    Prefs.Set("LogVicePath", d.FileName);
                    exe = d.FileName;
                }
            }
            try
            {
                if (!File.Exists(path))
                {
                    Status("Nothing has been logged yet.");
                    return;
                }
                LogViceLink.Open(exe, path);
                Count("logvice_open");
                Status("Opened in LogVice: " + path);
            }
            catch (Exception ex) { Status("LogVice did not start: " + ex.Message); }
        }

        public static void OpenPath(string path)
        {
            try
            {
                Directory.CreateDirectory(path);
                Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "\"" + path + "\"");
            }
            catch (Exception) { }
        }

        public static void OpenUrl(string url)
        {
            if (!Message.IsWebLink(url)) return;
            try
            {
                // Through the signed-in user's shell, so the browser does not run as administrator.
                if (Program.IsAdmin) Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "\"" + url + "\"");
                else Process.Start(url);
            }
            catch (Exception) { }
        }

        // Like OpenUrl, but for the sign-in page: it throws when the address is not https or the browser does not start,
        // so the caller can switch to the device code.
        public static void OpenUrlOrThrow(string url)
        {
            Uri u;
            if (string.IsNullOrEmpty(url) || !Uri.TryCreate(url, UriKind.Absolute, out u) || u.Scheme != Uri.UriSchemeHttps)
                throw new InvalidOperationException("the sign-in address is not a secure web address");
            if (Program.IsAdmin) Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "\"" + url + "\"");
            else Process.Start(url);
        }

        // ---------- dialogs ----------

        void OpenSettings()
        {
            Count("settings");
            RunSettings(this, null);
        }

        // Settings, on a page when one is named. The theme and the brands are read again when it closes.
        void RunSettings(IWin32Window owner, string pageId)
        {
            using (SettingsDialog d = new SettingsDialog(theme, pageId))
            {
                d.ThemeChanged += delegate
                {
                    theme = Theme.Named(Theme.SavedName());
                    ApplyTheme();
                };
                d.ShowDialog(owner);
            }
            UseBrand(brand != null ? FindBrand(brand.Name) : null, false);
            ComposeChanged();
        }

        void About()
        {
            using (AboutDialog d = new AboutDialog(theme)) d.ShowDialog(this);
        }

        // ---------- window ----------

        protected override bool ProcessCmdKey(ref System.Windows.Forms.Message msg, Keys keyData)
        {
            try
            {
                // The palette and the places of the new layout first, then Back and Forward.
                if (ShellKey(keyData)) return true;
                if (HandleNavKey(keyData)) return true;
                switch (keyData)
                {
                    case Keys.F5: Reload(); return true;
                    case Keys.F1:
                        if (shellNew && shellSidebar != null) ShellHelp(new Point(Dpi.S(16), Math.Max(0, shellSidebar.Height - Dpi.S(40))));
                        else OpenHelpMenu(bHelp);
                        return true;
                    case Keys.Control | Keys.Shift | Keys.C: CopyForTicket(); return true;
                    case Keys.Control | Keys.Enter: Send(); return true;
                    case Keys.Control | Keys.Shift | Keys.Enter: TestHere(); return true;
                    case Keys.Control | Keys.T: TenantMenu(); return true;
                    case Keys.Control | Keys.Oemcomma: OpenSettings(); return true;
                    case Keys.Control | Keys.F: tabs.Selected = TabDevices; search.Focus(); search.SelectAll(); return true;
                    case Keys.Escape:
                        if (CloseWelcome()) return true;
                        if (search.Focused && search.Text.Length > 0) { search.Text = ""; return true; }
                        break;
                }
            }
            catch (Exception ex)
            {
                Safe.Report(ex);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        void LoadBounds()
        {
            string b = Prefs.Get("Bounds", null);
            if (b == null) return;
            string[] p = b.Split(',');
            int x, y, w, h;
            if (p.Length != 4 || !int.TryParse(p[0], out x) || !int.TryParse(p[1], out y) || !int.TryParse(p[2], out w) || !int.TryParse(p[3], out h)) return;
            Rectangle r = new Rectangle(x, y, w, h);
            foreach (Screen s in Screen.AllScreens)
            {
                if (!s.WorkingArea.IntersectsWith(r)) continue;
                StartPosition = FormStartPosition.Manual;
                Bounds = r;
                if (Prefs.Get("Maximized", "0") == "1") WindowState = FormWindowState.Maximized;
                return;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            closing.Set();
            Engine.Logged -= OnLogged;
            Rectangle r = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            Prefs.Set("Bounds", r.X + "," + r.Y + "," + r.Width + "," + r.Height);
            Prefs.Set("Maximized", WindowState == FormWindowState.Maximized ? "1" : "0");
            base.OnFormClosing(e);
        }
    }

    sealed class MenuColors : ProfessionalColorTable
    {
        readonly Theme t;

        public MenuColors(Theme theme)
        {
            t = theme;
            UseSystemColors = false;
        }

        public override Color ToolStripDropDownBackground { get { return t.Card; } }
        public override Color MenuBorder { get { return t.Divider; } }
        public override Color MenuItemBorder { get { return t.Hover; } }
        public override Color MenuItemSelected { get { return t.Hover; } }
        public override Color MenuItemSelectedGradientBegin { get { return t.Hover; } }
        public override Color MenuItemSelectedGradientEnd { get { return t.Hover; } }
        public override Color ImageMarginGradientBegin { get { return t.Card; } }
        public override Color ImageMarginGradientMiddle { get { return t.Card; } }
        public override Color ImageMarginGradientEnd { get { return t.Card; } }
        public override Color SeparatorDark { get { return t.Divider; } }
        public override Color SeparatorLight { get { return t.Divider; } }
    }
}
