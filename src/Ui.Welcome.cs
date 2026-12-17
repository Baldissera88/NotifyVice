namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Globalization;
    using System.Windows.Forms;

    // A large choice on the start page: a glyph, a title and one or two plain sentences.
    public sealed class WelcomeCard : FlatControl
    {
        public string Glyph, Title, Desc;

        // The one card to start with: drawn with the accent.
        public bool Primary;

        public WelcomeCard(string glyph, string title, string desc)
        {
            Glyph = glyph;
            Title = title;
            Desc = desc;
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = title;
            AccessibleDescription = desc;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        int TextX
        {
            get { return Fonts.Icons != null && !string.IsNullOrEmpty(Glyph) ? Dpi.S(64) : Dpi.S(22); }
        }

        public int Measure(int width)
        {
            int tw = Math.Max(Dpi.S(80), width - TextX - Dpi.S(20));
            return Math.Max(Dpi.S(96), Dpi.S(20) + Fonts.UiSemibold.Height + Dpi.S(6) + Draw.WrapHeight(Desc, Fonts.Ui, tw) + Dpi.S(20));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : T.Bg);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Shapes.Fill(g, r, Dpi.S(8), down ? T.Pressed : hover || Primary ? Theme.Mix(T.Card, T.Accent, (T.IsDark ? 0.08f : 0.05f) * (Primary && hover ? 2 : 1)) : T.Card);
            Shapes.Stroke(g, r, Dpi.S(8), Primary || hover || (Focused && ShowFocusCues) ? T.Accent : T.Divider, Primary ? Math.Max(1f, Dpi.S(1.5f)) : 1f);
            if (Fonts.Icons != null && !string.IsNullOrEmpty(Glyph)) Draw.Glyph(g, Glyph, new Rectangle(Dpi.S(20), Dpi.S(20), Dpi.S(28), Dpi.S(28)), T.Accent);
            int x = TextX, tw = Math.Max(0, Width - x - Dpi.S(20));
            int y = Dpi.S(20);
            Draw.Text(g, Title, Fonts.UiSemibold, new Rectangle(x, y, tw, Fonts.UiSemibold.Height + 2), T.Text, Draw.Line);
            y += Fonts.UiSemibold.Height + Dpi.S(6);
            Draw.Text(g, Desc, Fonts.Ui, new Rectangle(x, y, tw, Math.Max(0, Height - y)), T.Text2, Draw.Wrap);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    }

    // The heading of the start page: the NotifyVice mark, a title and one line under it.
    public sealed class WelcomeHead : FlatControl
    {
        public string Title, Desc;
        public bool Mark = true;
        // Room kept free on the right, for a button that lies over the heading.
        public int Inset;

        public WelcomeHead(string title, string desc)
        {
            Title = title;
            Desc = desc;
            TabStop = false;
            SetStyle(ControlStyles.Selectable, false);
        }

        int TextX
        {
            get { return Mark ? Dpi.S(76) : 0; }
        }

        public int Measure(int width)
        {
            return Math.Max(Mark ? Dpi.S(64) : 0, Fonts.Title.Height + Dpi.S(6) + Draw.WrapHeight(Desc, Fonts.Ui, Math.Max(Dpi.S(80), width - TextX - Inset)) + Dpi.S(4));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : T.Bg);
            if (Mark) Draw.Mark(g, new RectangleF(0, 0, Dpi.S(60), Dpi.S(60)));
            int x = TextX, tw = Math.Max(0, Width - x - Inset);
            Draw.Text(g, Title, Fonts.Title, new Rectangle(x, 0, tw, Fonts.Title.Height + 2), T.Text, Draw.Line);
            int y = Fonts.Title.Height + Dpi.S(6);
            Draw.Text(g, Desc, Fonts.Ui, new Rectangle(x, y, tw, Math.Max(0, Height - y)), T.Text2, Draw.Wrap);
        }
    }

    // One of the last sent messages on the start page. A click opens it on the Sent tab.
    public sealed class StartRecentRow : FlatControl
    {
        public readonly Sent Item;

        public StartRecentRow(Sent item)
        {
            Item = item;
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = item.Title;
        }

        public static int Measure()
        {
            return Fonts.UiSemibold.Height + Fonts.Small.Height + Dpi.S(26);
        }

        string Detail
        {
            get
            {
                List<string> parts = new List<string>();
                string when = Txt.LocalShort(Item.CreatedUtc);
                if (when.Length > 0) parts.Add(when);
                if (Item.Message != null) parts.Add(Item.Message.Severity.ToString());
                if (!string.IsNullOrEmpty(Item.TargetText)) parts.Add(Item.TargetText);
                return string.Join(" · ", parts.ToArray());
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : T.Bg);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Shapes.Fill(g, r, Dpi.S(6), down ? T.Pressed : hover ? T.Hover : T.Card);
            Shapes.Stroke(g, r, Dpi.S(6), hover || (Focused && ShowFocusCues) ? T.Accent : T.Divider, 1f);
            string summary = Item.Summary.Length > 0 ? Item.Summary : "Results not read yet";
            int sw = Math.Min(Width / 2, Draw.Measure(summary, Fonts.Small).Width + Dpi.S(8));
            int x = Dpi.S(16), tw = Math.Max(0, Width - x - sw - Dpi.S(28));
            int y = Dpi.S(10);
            Draw.Text(g, Item.Title, Fonts.UiSemibold, new Rectangle(x, y, tw, Fonts.UiSemibold.Height + 2), T.Text, Draw.Line);
            Draw.Text(g, Detail, Fonts.Small, new Rectangle(x, y + Fonts.UiSemibold.Height + Dpi.S(2), tw, Fonts.Small.Height + 2), T.Text3, Draw.Line);
            Draw.Text(g, summary, Fonts.Small, new Rectangle(Width - sw - Dpi.S(16), 0, sw, Height), T.Text2, Draw.Line | TextFormatFlags.Right);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    }

    // The usage data row of the start page: what the setting is now, and the buttons to change it and to see what is sent.
    // Only made when the main window has a usage data hook.
    public sealed class StartUsageRow : FlatControl
    {
        readonly FlatButton toggle = new FlatButton("Turn on", null);
        readonly FlatButton what = new FlatButton("What is sent", null);

        public StartUsageRow()
        {
            toggle.Compact = true;
            what.Compact = true;
            toggle.Click += Safe.Wrap(delegate
            {
                if (AppHooks.SetUsage != null && AppHooks.UsageOn != null) AppHooks.SetUsage(!AppHooks.UsageOn());
                Reread();
            });
            what.Click += Safe.Wrap(delegate { if (AppHooks.UsageWhatIsSent != null) AppHooks.UsageWhatIsSent(FindForm()); });
            Controls.Add(toggle);
            Controls.Add(what);
            what.Visible = AppHooks.UsageWhatIsSent != null;
            toggle.Visible = AppHooks.SetUsage != null;
            Reread();
        }

        bool On
        {
            get { return AppHooks.UsageOn != null && AppHooks.UsageOn(); }
        }

        string Title
        {
            get { return "Anonymous usage data"; }
        }

        string Desc
        {
            get
            {
                return On ? "On. NotifyVice counts which features you use. It never sends message text, names or devices."
                    : "Off. NotifyVice sends nothing about how you use it unless you turn this on.";
            }
        }

        void Reread()
        {
            toggle.Text = On ? "Turn off" : "Turn on";
            toggle.AutoWidth();
            what.AutoWidth();
            PlaceButtons();
            Invalidate();
        }

        int ButtonsWidth
        {
            get { return (toggle.Visible ? toggle.Width + Dpi.S(8) : 0) + (what.Visible ? what.Width : 0); }
        }

        int TextW(int width)
        {
            return Math.Max(Dpi.S(80), width - Dpi.S(20) - ButtonsWidth - Dpi.S(40));
        }

        public int Measure(int width)
        {
            return Math.Max(Dpi.S(64), Dpi.S(14) + Fonts.UiSemibold.Height + Dpi.S(4) + Draw.WrapHeight(Desc, Fonts.Ui, TextW(width)) + Dpi.S(14));
        }

        public override void ApplyTheme(Theme t)
        {
            base.ApplyTheme(t);
            toggle.ApplyTheme(t);
            what.ApplyTheme(t);
        }

        void PlaceButtons()
        {
            int x = Width - Dpi.S(20);
            int y = Math.Max(0, (Height - toggle.Height) / 2);
            if (what.Visible) { x -= what.Width; what.Location = new Point(x, y); x -= Dpi.S(8); }
            if (toggle.Visible) { x -= toggle.Width; toggle.Location = new Point(x, y); }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            PlaceButtons();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : T.Bg);
            Draw.Card(g, ClientRectangle, T);
            int x = Dpi.S(20), tw = TextW(Width);
            int th = Fonts.UiSemibold.Height, dh = Draw.WrapHeight(Desc, Fonts.Ui, tw);
            int y = Math.Max(Dpi.S(8), (Height - th - Dpi.S(4) - dh) / 2);
            Draw.Text(g, Title, Fonts.UiSemibold, new Rectangle(x, y, tw, th + 2), T.Text, Draw.Line);
            Draw.Text(g, Desc, Fonts.Ui, new Rectangle(x, y + th + Dpi.S(4), tw, dh + 2), T.Text2, Draw.Wrap);
        }
    }

    // The start page in the main window: four ways to begin, the last sent messages of this tenant, and the usage data row.
    public sealed class StartPage : Panel, IThemed
    {
        // What the page shows. The main window fills it each time the page opens.
        public sealed class Content
        {
            public string TenantTitle = "Add a tenant", TenantDesc = "";
            // The newest first, at most five.
            public List<Sent> Recent = new List<Sent>();
            // Said under the heading when there is nothing to list.
            public string RecentNote = "";
            public bool TryNew;
            public bool First;
        }

        public const string Write = "write", Test = "test", Tenant = "tenant", Look = "look";
        public event Action<string> Chosen;
        public event Action<Sent> SentChosen;
        public event EventHandler TryNewClicked, Closed;

        Theme theme = Theme.Light();
        readonly Panel col = new Panel();
        readonly List<Control> items = new List<Control>();
        FlatButton tryNew;
        WelcomeHead head;
        WelcomeCard first;
        Vice.Shared.VersionCard versionCard;

        public StartPage()
        {
            Dock = DockStyle.Fill;
            AutoScroll = true;
            ThemedScroll.Attach(this, delegate { return theme; });
            DoubleBuffered = true;
            Controls.Add(col);
            Resize += delegate { Relayout(); };
        }

        // The installed version and the update check, under the headline. Set once by the window.
        public Vice.Shared.VersionCard VersionCard
        {
            get { return versionCard; }
            set
            {
                if (versionCard != null || value == null) return;
                versionCard = value;
                versionCard.Relayout += delegate { Relayout(); };
                col.Controls.Add(versionCard);
                Relayout();
            }
        }

        public void Fill(Content c)
        {
            Clear();
            head = new WelcomeHead(c.First ? "Welcome to NotifyVice" : "NotifyVice", "Send a message to the Windows devices in Intune and see who has read it.");
            Add(head);
            if (c.TryNew)
            {
                tryNew = new FlatButton("Try the new UI", null);
                tryNew.Compact = true;
                tryNew.AutoWidth();
                tryNew.Click += Safe.Wrap(delegate { if (TryNewClicked != null) TryNewClicked(this, EventArgs.Empty); });
                head.Inset = tryNew.Width + Dpi.S(16);
                col.Controls.Add(tryNew);
                items.Add(tryNew);
            }
            first = Card(Glyphs3.Edit, "Write a message", "Write a title and a message, choose the devices and send it.", Write);
            first.Primary = true;
            Add(first);
            Add(Card(Glyphs3.Play, "Test on this PC", "See the message on this PC the way a device shows it. No tenant or sign-in is needed.", Test));
            Add(Card(Glyphs3.Org, c.TenantTitle, c.TenantDesc, Tenant));
            Add(Card(Glyphs.Search, "Look around", "Open a made-up tenant, Contoso (demo), with devices and sent messages. Nothing is sent and nothing is saved.", Look));

            Label recent = new Label();
            recent.AutoSize = false;
            recent.Text = "Recently sent";
            recent.Font = Fonts.UiSemibold;
            recent.Tag = "section";
            recent.Height = Fonts.UiSemibold.Height + Dpi.S(8);
            recent.TextAlign = ContentAlignment.BottomLeft;
            Add(recent);
            if (c.Recent.Count == 0)
            {
                Label none = new Label();
                none.AutoSize = false;
                none.Text = c.RecentNote;
                none.Font = Fonts.Ui;
                none.Tag = "quiet";
                none.Height = Fonts.Ui.Height + Dpi.S(8);
                none.TextAlign = ContentAlignment.MiddleLeft;
                none.AutoEllipsis = true;
                Add(none);
            }
            foreach (Sent s in c.Recent)
            {
                StartRecentRow row = new StartRecentRow(s);
                Sent picked = s;
                row.Click += Safe.Wrap(delegate { if (SentChosen != null) SentChosen(picked); });
                row.Tag = "row";
                Add(row);
            }
            if (AppHooks.UsageOn != null)
            {
                // Showing the row is the question, so the window at the third start does not ask again.
                if (AppHooks.UsageAsked != null) AppHooks.UsageAsked();
                StartUsageRow usage = new StartUsageRow();
                usage.Tag = "usage";
                Add(usage);
            }
            FlowLayoutPanel foot = new FlowLayoutPanel();
            foot.WrapContents = false;
            foot.Height = Dpi.S(36);
            FlatButton close = new FlatButton("Close", null);
            close.Compact = true;
            close.AutoWidth();
            close.Margin = new Padding(0, 0, Dpi.S(8), 0);
            close.Click += Safe.Wrap(delegate { if (Closed != null) Closed(this, EventArgs.Empty); });
            foot.Controls.Add(close);
            Label quiet = new Label();
            quiet.AutoSize = true;
            quiet.Text = "Help > Welcome shows this page again.";
            quiet.Font = Fonts.Small;
            quiet.Tag = "quiet";
            quiet.Margin = new Padding(Dpi.S(8), Dpi.S(9), 0, 0);
            foot.Controls.Add(quiet);
            Add(foot);
            ApplyTheme(theme);
            AutoScrollPosition = new Point(0, 0);
            Relayout();
        }

        // Puts the focus on the first card, so Enter starts a message.
        public void FocusFirst()
        {
            if (first != null) first.Focus();
        }

        protected override bool ProcessCmdKey(ref System.Windows.Forms.Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape && Visible)
            {
                if (Closed != null) Closed(this, EventArgs.Empty);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        WelcomeCard Card(string glyph, string title, string desc, string id)
        {
            WelcomeCard c = new WelcomeCard(glyph, title, desc);
            c.Tag = "choice";
            c.Click += Safe.Wrap(delegate { if (Chosen != null) Chosen(id); });
            return c;
        }

        void Clear()
        {
            foreach (Control c in items) c.Dispose();
            items.Clear();
            col.Controls.Clear();
            if (versionCard != null) col.Controls.Add(versionCard);
            tryNew = null;
            head = null;
            first = null;
        }

        void Add(Control c)
        {
            items.Add(c);
            col.Controls.Add(c);
        }

        static int Measure(Control c, int w)
        {
            if (c is WelcomeCard) return ((WelcomeCard)c).Measure(w);
            if (c is WelcomeHead) return ((WelcomeHead)c).Measure(w);
            if (c is StartUsageRow) return ((StartUsageRow)c).Measure(w);
            if (c is StartRecentRow) return StartRecentRow.Measure();
            return c.Height;
        }

        bool laying;

        void Relayout()
        {
            if (laying) return;
            laying = true;
            try { Lay(); }
            finally { laying = false; }
        }

        // A column at most 860 wide in the middle. The four cards go in two columns when there is room. The width leaves room
        // for the scroll bar either way, so the bar coming or going does not move the column.
        void Lay()
        {
            int pad = Dpi.S(24);
            int avail = Width - SystemInformation.VerticalScrollBarWidth;
            int w = Math.Min(Dpi.S(860), Math.Max(Dpi.S(300), avail - pad * 2));
            int gap = Dpi.S(12);
            bool two = w >= Dpi.S(620);
            int cw = two ? (w - gap) / 2 : w;
            int y = 0;
            col.SuspendLayout();
            for (int i = 0; i < items.Count; i++)
            {
                Control c = items[i];
                if (c == tryNew)
                {
                    c.SetBounds(w - c.Width, 0, c.Width, c.Height);
                    continue;
                }
                if ("choice".Equals(c.Tag) && two && i + 1 < items.Count && "choice".Equals(items[i + 1].Tag))
                {
                    Control n = items[i + 1];
                    int h = Math.Max(Measure(c, cw), Measure(n, cw));
                    c.SetBounds(0, y, cw, h);
                    n.SetBounds(cw + gap, y, w - cw - gap, h);
                    y += h + gap;
                    i++;
                    continue;
                }
                int ch = Measure(c, w);
                if (c is WelcomeHead)
                {
                    c.SetBounds(0, y, w, ch);
                    y += ch + Dpi.S(24);
                    if (versionCard != null && versionCard.Visible)
                    {
                        int vh = versionCard.Measure(w);
                        versionCard.SetBounds(0, y, w, vh);
                        y += vh + Dpi.S(24);
                    }
                    continue;
                }
                if ("section".Equals(c.Tag)) y += Dpi.S(8);
                if (c is FlowLayoutPanel) y += Dpi.S(8);
                c.SetBounds(0, y, w, ch);
                y += ch + ("row".Equals(c.Tag) ? Dpi.S(8) : gap);
            }
            col.ResumeLayout(true);
            if (tryNew != null) tryNew.BringToFront();
            int top = Math.Max(Dpi.S(28), (ClientSize.Height - y) / 3);
            col.SetBounds(Math.Max(pad, (avail - w) / 2), top + AutoScrollPosition.Y, w, y + Dpi.S(24));
            foreach (Control c in items) c.Invalidate();
        }

        public void ApplyTheme(Theme t)
        {
            theme = t;
            BackColor = t.Bg;
            ForeColor = t.Text;
            col.BackColor = t.Bg;
            foreach (Control c in items) Recolor(c, t);
            if (versionCard != null) versionCard.Invalidate();
            Invalidate(true);
        }

        static void Recolor(Control c, Theme t)
        {
            IThemed th = c as IThemed;
            if (th != null) { th.ApplyTheme(t); return; }
            Label l = c as Label;
            if (l != null)
            {
                l.ForeColor = "quiet".Equals(l.Tag) ? t.Text3 : "section".Equals(l.Tag) ? t.Text : t.Text2;
                l.BackColor = t.Bg;
                return;
            }
            c.BackColor = t.Bg;
            foreach (Control k in c.Controls) Recolor(k, t);
        }
    }

    // The start page inside the main window: it lies over the tabs until a tab is chosen or Esc is pressed.
    public sealed partial class MainForm
    {
        StartPage startPage;

        public bool WelcomeVisible
        {
            get { return startPage != null && startPage.Visible; }
        }

        void BuildStartPage()
        {
            if (startPage != null) return;
            startPage = new StartPage();
            startPage.Visible = false;
            startPage.Chosen += delegate (string id) { Safe.Run(delegate { StartChoice(id); }); };
            startPage.SentChosen += delegate (Sent s) { Safe.Run(delegate { OpenFromStart(s); }); };
            startPage.VersionCard = NewVersionCard();
            startPage.TryNewClicked += delegate { Safe.Run(delegate { TryNewLayout(); }); };
            startPage.Closed += delegate { Safe.Run(delegate { CloseWelcome(); }); };
            // Any tab leaves the start page, also the one that is selected already.
            tabs.SelectedChanged += delegate { CloseWelcome(); };
            tabs.MouseUp += delegate { CloseWelcome(); };
            themed.Add(startPage);
            content.Controls.Add(startPage);
            startPage.ApplyTheme(theme);
        }

        StartPage.Content StartContent()
        {
            StartPage.Content c = new StartPage.Content();
            c.First = RealTenantCount() == 0 && !demo;
            if (tenant == null)
            {
                c.TenantTitle = "Add a tenant";
                c.TenantDesc = "Add the Microsoft Entra tenant you send from. You sign in with your own admin account.";
                c.RecentNote = "Add a tenant to see the messages you sent.";
            }
            else if (Api == null)
            {
                c.TenantTitle = "Sign in";
                c.TenantDesc = "Sign in to " + tenant.Label + " to see its devices and send messages.";
                c.RecentNote = "Sign in to see the messages you sent.";
            }
            else
            {
                c.TenantTitle = "Add a tenant";
                c.TenantDesc = "Add another tenant, or change the ones you have. You are signed in to " + tenant.Label + ".";
                c.RecentNote = "No messages sent from NotifyVice in this tenant yet.";
            }
            if (tenant != null && Api != null)
            {
                List<Sent> list = new List<Sent>(sent);
                list.Sort(delegate (Sent a, Sent b) { return Nullable.Compare(b.CreatedUtc, a.CreatedUtc); });
                for (int i = 0; i < list.Count && c.Recent.Count < 5; i++) c.Recent.Add(list[i]);
            }
            string layout = AppHooks.CurrentLayout != null ? AppHooks.CurrentLayout() : null;
            c.TryNew = AppHooks.SetLayout != null && AppHooks.CurrentLayout != null && !string.Equals(layout, "new", StringComparison.OrdinalIgnoreCase);
            return c;
        }

        // Shows the start page over the tabs.
        partial void ShowWelcome()
        {
            BuildStartPage();
            startPage.Fill(StartContent());
            startPage.Visible = true;
            startPage.BringToFront();
            startPage.FocusFirst();
        }

        // Reads the page again while it is open, for when the tenant, the sign-in or the sent list changed.
        void RefreshWelcome()
        {
            if (!WelcomeVisible) return;
            startPage.Fill(StartContent());
        }

        // Closes the start page. Returns false when it was not open, so a key handler can pass the key on.
        bool CloseWelcome()
        {
            if (!WelcomeVisible) return false;
            startPage.Visible = false;
            ShowView();
            return true;
        }

        void StartChoice(string id)
        {
            switch (id)
            {
                case StartPage.Write:
                    CloseWelcome();
                    tabs.Selected = TabCompose;
                    tTitle.Focus();
                    break;
                case StartPage.Test:
                    CloseWelcome();
                    tabs.Selected = TabCompose;
                    if (tTitle.Text.Trim().Length == 0)
                    {
                        tTitle.Focus();
                        Status("Write a title and a message, then select Test on this PC.");
                    }
                    else TestHere();
                    break;
                case StartPage.Tenant:
                    if (tenant != null && Api == null) SignIn();
                    else AddOrManageTenants();
                    RefreshWelcome();
                    break;
                case StartPage.Look:
                    LookAround();
                    break;
            }
        }

        void OpenFromStart(Sent s)
        {
            CloseWelcome();
            tabs.Selected = TabSent;
            messages.Select(s);
            Remember();
        }

        void TryNewLayout()
        {
            CloseWelcome();
            if (AppHooks.SetLayout != null) AppHooks.SetLayout("new");
        }

        // Adds the demo tenant "Contoso (demo)" next to the tenants and opens it for this run. It is not saved.
        partial void LookAround()
        {
            if (busy)
            {
                Status("Wait until the send has finished.");
                return;
            }
            StartDemo();
            Count("look_around");
            CloseWelcome();
            tabs.Selected = TabSent;
            Status("Looking around Contoso (demo). Nothing is sent and nothing is saved.");
        }
    }
}
