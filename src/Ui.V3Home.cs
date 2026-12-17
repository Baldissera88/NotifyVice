namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Globalization;
    using System.Windows.Forms;

    // A card of the Home page: a rounded surface that holds its own buttons and passes the wheel on to the page.
    public abstract class HomeCard : FlatControl
    {
        protected const int Pad = 18;
        // A command of the window (ShellCommands), "go:<place>" or "open:<script id>".
        public Action<string> Run;

        protected HomeCard()
        {
            TabStop = false;
            SetStyle(ControlStyles.Selectable, false);
        }

        public abstract int Measure(int width);
        public abstract void Show(HomeModel m);

        protected void Raise(string command)
        {
            if (Run != null && command != null) Run(command);
        }

        protected void Surface(Graphics g)
        {
            g.Clear(Parent != null ? Parent.BackColor : T.Bg);
            Draw.Card(g, new Rectangle(0, 0, Width, Height), T);
        }

        protected void Caption(Graphics g, string text, int x, int y, int w)
        {
            Draw.Text(g, text, Fonts.SmallSemibold, new Rectangle(x, y, w, Fonts.SmallSemibold.Height + 2), T.Text3, Draw.Line);
        }

        protected static int CaptionHeight
        {
            get { return Fonts.SmallSemibold.Height + Dpi.S(8); }
        }

        protected FlatButton Make(string text, string glyph, string command, bool primary)
        {
            FlatButton b = new FlatButton(text, glyph);
            b.Primary = primary;
            b.Click += Safe.Wrap(delegate { Raise(command); });
            Controls.Add(b);
            return b;
        }

        public override void ApplyTheme(Theme t)
        {
            base.ApplyTheme(t);
            foreach (Control c in Controls) { IThemed th = c as IThemed; if (th != null) th.ApplyTheme(t); }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            ScrollableControl p = Parent != null ? Parent.Parent as ScrollableControl : null;
            if (p != null)
            {
                int y = -p.AutoScrollPosition.Y - e.Delta / 120 * Dpi.S(80);
                p.AutoScrollPosition = new Point(0, Math.Max(0, y));
                return;
            }
            base.OnMouseWheel(e);
        }

        protected static string Count(int n, string one, string many)
        {
            return Txt.Plural(n, one, many);
        }
    }

    // The tenant: its name, whether you are signed in, and the button for the next step.
    public sealed class TenantCard : HomeCard
    {
        HomeModel m = new HomeModel();
        readonly FlatButton bMain, bSecond;
        string mainCommand = ShellCommands.AddTenant;

        public TenantCard()
        {
            bMain = new FlatButton("Add a tenant", Glyphs3.Add);
            bMain.Primary = true;
            bMain.Click += Safe.Wrap(delegate { Raise(mainCommand); });
            Controls.Add(bMain);
            bSecond = Make("Manage tenants", Glyphs3.Org, ShellCommands.AddTenant, false);
            bSecond.Compact = true;
            bSecond.AutoWidth();
            AccessibleName = "Tenant";
        }

        public override void Show(HomeModel model)
        {
            m = model;
            if (!m.HasTenant) SetMain("Add a tenant", Glyphs3.Add, ShellCommands.AddTenant);
            else if (m.Demo) SetMain("Refresh", Glyphs.Refresh, ShellCommands.Refresh);
            else if (!m.SignedIn) SetMain("Sign in", Glyphs.Shield, ShellCommands.SignIn);
            else SetMain("Refresh", Glyphs.Refresh, ShellCommands.Refresh);
            bSecond.Visible = m.HasTenant && !m.Demo;
            PerformLayout();
            Invalidate();
        }

        void SetMain(string text, string glyph, string command)
        {
            bMain.Text = text;
            bMain.Glyph = glyph;
            bMain.AutoWidth();
            mainCommand = command;
            bMain.Primary = command != ShellCommands.Refresh;
        }

        public override int Measure(int width)
        {
            return Dpi.S(Pad) * 2 + CaptionHeight + Fonts.Title.Height + Dpi.S(4) + Fonts.Ui.Height + Dpi.S(4) + Fonts.Small.Height + Dpi.S(16) + Dpi.S(32);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (bMain == null || bSecond == null) return;
            int x = Dpi.S(Pad), y = Height - Dpi.S(Pad) - bMain.Height;
            bMain.Location = new Point(x, y);
            bSecond.Location = new Point(bMain.Right + Dpi.S(8), y);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Surface(g);
            int x = Dpi.S(Pad), w = Width - x * 2, y = Dpi.S(Pad);
            Caption(g, "TENANT", x, y, w);
            y += CaptionHeight;
            Draw.Text(g, m.HasTenant ? m.TenantLabel : "No tenant", Fonts.Title, new Rectangle(x, y, w, Fonts.Title.Height + 2), T.Text, Draw.Line);
            y += Fonts.Title.Height + Dpi.S(4);
            string state = m.Demo ? "Made-up data. Nothing is sent." : m.StateLine;
            Draw.Text(g, state, Fonts.Ui, new Rectangle(x, y, w, Fonts.Ui.Height + 2), T.Text2, Draw.Line);
            y += Fonts.Ui.Height + Dpi.S(4);
            List<string> facts = new List<string>();
            if (m.SignedIn && m.Devices >= 0) facts.Add(Count(m.Devices, "Windows device", "Windows devices"));
            if (m.SignedIn) facts.Add(Count(m.SentCount, "sent message", "sent messages"));
            Draw.Text(g, string.Join(" · ", facts.ToArray()), Fonts.Small, new Rectangle(x, y, w, Fonts.Small.Height + 2), T.Text3, Draw.Line);
        }
    }

    // The three ways to start: write, test, and look around.
    public sealed class QuickCard : HomeCard
    {
        readonly FlatButton bWrite, bTest, bLook;
        readonly string[] notes = { "Write a message and choose who gets it.", "Show it on this PC the way a device shows it.", "Open a made-up tenant with made-up devices. Nothing is sent." };
        HomeModel m = new HomeModel();

        public QuickCard()
        {
            bWrite = Make("Write a message", Glyphs3.Edit, ShellCommands.Write, true);
            bTest = Make("Test on this PC", Glyphs3.Play, ShellCommands.Test, false);
            bLook = Make("Look around", Glyphs3.Globe, ShellCommands.Look, false);
            AccessibleName = "Quick actions";
        }

        public override void Show(HomeModel model)
        {
            m = model;
            bLook.Visible = !m.Demo;
            PerformLayout();
            Invalidate();
        }

        int RowH { get { return Dpi.S(44); } }

        int Rows { get { return bLook.Visible ? 3 : 2; } }

        public override int Measure(int width)
        {
            return Dpi.S(Pad) * 2 + CaptionHeight + 3 * RowH;
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (bWrite == null || bTest == null || bLook == null) return;
            FlatButton[] list = { bWrite, bTest, bLook };
            int wide = 0;
            foreach (FlatButton b in list) wide = Math.Max(wide, b.Width);
            int y = Dpi.S(Pad) + CaptionHeight;
            foreach (FlatButton b in list)
            {
                b.Width = wide;
                b.Location = new Point(Dpi.S(Pad), y + (RowH - b.Height) / 2);
                y += RowH;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Surface(g);
            int x = Dpi.S(Pad);
            Caption(g, "QUICK ACTIONS", x, Dpi.S(Pad), Width - x * 2);
            int y = Dpi.S(Pad) + CaptionHeight;
            int left = x + bWrite.Width + Dpi.S(14);
            for (int i = 0; i < Rows; i++)
            {
                Draw.Text(g, notes[i], Fonts.Small, new Rectangle(left, y, Math.Max(0, Width - left - x), RowH), T.Text3, Draw.Line);
                y += RowH;
            }
        }
    }

    // The five newest messages with how far they reached.
    public sealed class LastSentCard : HomeCard
    {
        HomeModel m = new HomeModel();
        readonly FlatButton bAll;
        int hot = -1;

        public LastSentCard()
        {
            bAll = Make("Go to Sent", Glyphs3.Send, "go:" + ShellPlaces.Sent, false);
            bAll.Compact = true;
            bAll.AutoWidth();
            Cursor = Cursors.Default;
            AccessibleName = "Last sent";
        }

        int RowH { get { return Dpi.S(52); } }

        public override void Show(HomeModel model)
        {
            m = model;
            bAll.Visible = m.SentCount > 0;
            hot = -1;
            PerformLayout();
            Invalidate();
        }

        int RowCount { get { return Math.Max(1, m.Recent.Count); } }

        public override int Measure(int width)
        {
            return Dpi.S(Pad) * 2 + CaptionHeight + RowCount * RowH + Dpi.S(12) + Dpi.S(32);
        }

        Rectangle RowRect(int i)
        {
            return new Rectangle(Dpi.S(Pad) - Dpi.S(8), Dpi.S(Pad) + CaptionHeight + i * RowH, Width - Dpi.S(Pad) * 2 + Dpi.S(16), RowH);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (bAll == null) return;
            bAll.Location = new Point(Dpi.S(Pad), Height - Dpi.S(Pad) - bAll.Height);
        }

        int IndexAt(Point p)
        {
            for (int i = 0; i < m.Recent.Count; i++) if (RowRect(i).Contains(p)) return i;
            return -1;
        }

        protected override AccessibleObject CreateAccessibilityInstance()
        {
            PaintedAccessible a = new PaintedAccessible(this, AccessibleRole.List);
            a.Count = delegate { return m.Recent.Count; };
            a.ItemName = delegate (int i) { HomeSent s = m.Recent[i]; return s.Title + ", " + s.When + ", " + s.Summary; };
            a.ItemBounds = RowRect;
            a.ItemSelected = delegate { return false; };
            a.Pick = delegate (int i) { Raise("open:" + m.Recent[i].ScriptId); };
            return a;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int i = IndexAt(e.Location);
            if (i != hot) { hot = i; Cursor = i >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hot = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            int i = IndexAt(e.Location);
            if (e.Button == MouseButtons.Left && i >= 0) Raise("open:" + m.Recent[i].ScriptId);
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Surface(g);
            int x = Dpi.S(Pad), w = Width - x * 2;
            Caption(g, "LAST SENT", x, Dpi.S(Pad), w);
            if (m.Recent.Count == 0)
            {
                Rectangle r = RowRect(0);
                string none = !m.HasTenant ? "Add a tenant to send messages." : !m.SignedIn ? "Sign in to see the messages sent from this tenant." : "Nothing has been sent from this tenant yet.";
                Draw.Text(g, none, Fonts.Ui, new Rectangle(x, r.Y, w, r.Height), T.Text3, Draw.Line);
                return;
            }
            for (int i = 0; i < m.Recent.Count; i++)
            {
                Rectangle r = RowRect(i);
                HomeSent s = m.Recent[i];
                if (i == hot) Shapes.Fill(g, r, Dpi.S(6), T.Hover);
                int when = Draw.Measure(s.When, Fonts.Small).Width + Dpi.S(2);
                Draw.Text(g, s.Title, Fonts.UiSemibold, new Rectangle(x, r.Y + Dpi.S(7), Math.Max(0, w - when - Dpi.S(10)), Dpi.S(20)), T.Text, Draw.Line);
                Draw.Text(g, s.When, Fonts.Small, new Rectangle(x + w - when, r.Y + Dpi.S(7), when, Dpi.S(20)), T.Text3, Draw.Line);
                Color c = s.Tone == 2 ? T.ErrFg : s.Tone == 1 ? T.WarnFg : T.Text2;
                Draw.Text(g, s.Summary, Fonts.Small, new Rectangle(x, r.Y + Dpi.S(27), w, Dpi.S(18)), c, Draw.Line);
                if (i < m.Recent.Count - 1)
                    using (Pen p = new Pen(T.Divider)) g.DrawLine(p, x, r.Bottom - 1, x + w, r.Bottom - 1);
            }
        }
    }

    // Devices that have not shown a message yet, from the results read so far.
    public sealed class WaitingCard : HomeCard
    {
        HomeModel m = new HomeModel();
        readonly FlatButton bGo;
        int hot = -1;

        public WaitingCard()
        {
            bGo = Make("Go to Sent", Glyphs3.Send, "go:" + ShellPlaces.Sent, false);
            bGo.Compact = true;
            bGo.AutoWidth();
            AccessibleName = "Waiting devices";
        }

        int RowH { get { return Dpi.S(30); } }

        int BigH { get { return Fonts.Px(32, true).Height + Dpi.S(2); } }

        public override void Show(HomeModel model)
        {
            m = model;
            bGo.Visible = m.WaitingDevices > 0;
            hot = -1;
            PerformLayout();
            Invalidate();
        }

        public override int Measure(int width)
        {
            return Dpi.S(Pad) * 2 + CaptionHeight + BigH + Fonts.Small.Height + Dpi.S(10) + HomeModel.WaitingMax * RowH + Dpi.S(12) + Dpi.S(32);
        }

        Rectangle RowRect(int i)
        {
            int top = Dpi.S(Pad) + CaptionHeight + BigH + Fonts.Small.Height + Dpi.S(10);
            return new Rectangle(Dpi.S(Pad) - Dpi.S(8), top + i * RowH, Width - Dpi.S(Pad) * 2 + Dpi.S(16), RowH);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (bGo == null) return;
            bGo.Location = new Point(Dpi.S(Pad), Height - Dpi.S(Pad) - bGo.Height);
        }

        int IndexAt(Point p)
        {
            for (int i = 0; i < m.Waiting.Count; i++) if (RowRect(i).Contains(p)) return i;
            return -1;
        }

        protected override AccessibleObject CreateAccessibilityInstance()
        {
            PaintedAccessible a = new PaintedAccessible(this, AccessibleRole.List);
            a.Count = delegate { return m.Waiting.Count; };
            a.ItemName = delegate (int i) { HomeWaiting s = m.Waiting[i]; return s.Title + ", " + Count(s.Devices, "device waiting", "devices waiting"); };
            a.ItemBounds = RowRect;
            a.ItemSelected = delegate { return false; };
            a.Pick = delegate (int i) { Raise("open:" + m.Waiting[i].ScriptId); };
            return a;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int i = IndexAt(e.Location);
            if (i != hot) { hot = i; Cursor = i >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hot = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            int i = IndexAt(e.Location);
            if (e.Button == MouseButtons.Left && i >= 0) Raise("open:" + m.Waiting[i].ScriptId);
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Surface(g);
            int x = Dpi.S(Pad), w = Width - x * 2, y = Dpi.S(Pad);
            Caption(g, "WAITING DEVICES", x, y, w);
            y += CaptionHeight;
            Font big = T.Num(Fonts.Px(32, true));
            string n = m.WaitingDevices.ToString(CultureInfo.CurrentCulture);
            int nw = Draw.Measure(n, big).Width + Dpi.S(10);
            Draw.Text(g, n, big, new Rectangle(x, y, nw, BigH), m.WaitingDevices > 0 ? T.WarnFg : T.Text, Draw.Line);
            Draw.Text(g, m.WaitingDevices == 1 ? "device has not shown a message yet" : "devices have not shown a message yet", Fonts.Ui, new Rectangle(x + nw, y, Math.Max(0, w - nw), BigH), T.Text2, Draw.Line);
            y += BigH;
            string note = m.WaitingDevices > 0 ? "From the messages whose results were read." : "Nothing waits in the messages read so far. Open a message on Sent to read its results.";
            Draw.Text(g, note, Fonts.Small, new Rectangle(x, y, w, Fonts.Small.Height + 2), T.Text3, Draw.Line);
            for (int i = 0; i < m.Waiting.Count; i++)
            {
                Rectangle r = RowRect(i);
                HomeWaiting s = m.Waiting[i];
                if (i == hot) Shapes.Fill(g, r, Dpi.S(6), T.Hover);
                string cnt = s.Devices.ToString(CultureInfo.CurrentCulture) + " waiting";
                int cw = Draw.Measure(cnt, Fonts.Small).Width + Dpi.S(2);
                Draw.Text(g, s.Title, Fonts.Ui, new Rectangle(x, r.Y, Math.Max(0, w - cw - Dpi.S(10)), r.Height), T.Text, Draw.Line);
                Draw.Text(g, cnt, Fonts.Small, new Rectangle(x + w - cw, r.Y, cw, r.Height), T.WarnFg, Draw.Line);
            }
        }
    }

    // Home: where NotifyVice stands, the last messages, the quick actions and the devices that wait.
    public sealed class HomePage : ShellPage
    {
        readonly Panel col = new Panel();
        readonly TenantCard cTenant = new TenantCard();
        readonly QuickCard cQuick = new QuickCard();
        readonly LastSentCard cLast = new LastSentCard();
        readonly WaitingCard cWaiting = new WaitingCard();
        readonly HomeCard[] cards;
        string signature = "";
        Vice.Shared.VersionCard versionCard;

        public HomePage()
        {
            AutoScroll = true;
            HorizontalScroll.Enabled = false;
            HorizontalScroll.Visible = false;
            AccessibleName = "Home";
            cards = new HomeCard[] { cTenant, cQuick, cLast, cWaiting };
            foreach (HomeCard c in cards)
            {
                col.Controls.Add(c);
                c.Run = Dispatch;
            }
            Controls.Add(col);
            Resize += delegate { Relayout(); };
            ThemedScroll.Attach(this, delegate { return Theme; });
        }

        // The installed version and the update check, above the cards. Set once by the window.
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

        public override string Id { get { return ShellPlaces.Home; } }
        public override string Title { get { return "Home"; } }

        public override void Activate(ShellContext ctx, string state)
        {
            base.Activate(ctx, state);
            signature = "";
            DataChanged();
        }

        public override void DataChanged()
        {
            if (Ctx == null || Ctx.Home == null) return;
            HomeModel m = Ctx.Home();
            string sig = m.Signature;
            if (sig == signature) return;
            signature = sig;
            foreach (HomeCard c in cards) c.Show(m);
            Relayout();
        }

        public override void RefreshNow()
        {
            signature = "";
            DataChanged();
        }

        // The command of a button or a row: a command of the window, a place, or a message to open.
        void Dispatch(string command)
        {
            if (Ctx == null) return;
            if (command.StartsWith("go:", StringComparison.Ordinal)) { if (Ctx.Go != null) Ctx.Go(command.Substring(3)); }
            else if (command.StartsWith("open:", StringComparison.Ordinal)) { if (Ctx.OpenMessage != null) Ctx.OpenMessage(command.Substring(5)); }
            else if (Ctx.Run != null) Ctx.Run(command);
        }

        public override void ApplyTheme(Theme t)
        {
            base.ApplyTheme(t);
            col.BackColor = t.Bg;
            foreach (HomeCard c in cards) c.ApplyTheme(t);
            if (versionCard != null) versionCard.Invalidate();
        }

        // Two columns in a wide window, one in a narrow one.
        void Relayout()
        {
            if (cards == null) return;
            int pad = Dpi.S(4), gap = Dpi.S(16);
            int full = ClientSize.Width + (VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0);
            int w = Math.Max(Dpi.S(280), full - pad * 2);
            int h = Place(w, gap, false);
            if (h + Dpi.S(12) > ClientSize.Height) w = Math.Max(Dpi.S(280), full - SystemInformation.VerticalScrollBarWidth - pad * 2);
            col.SuspendLayout();
            h = Place(w, gap, true);
            col.ResumeLayout(true);
            col.SetBounds(pad, AutoScrollPosition.Y, w, h + Dpi.S(12));
            foreach (HomeCard c in cards) c.Invalidate();
        }

        int Place(int w, int gap, bool set)
        {
            bool two = w >= Dpi.S(860);
            int top = 0;
            if (versionCard != null && versionCard.Visible)
            {
                int vh = versionCard.Measure(w);
                if (set) versionCard.SetBounds(0, 0, w, vh);
                top = vh + gap;
            }
            if (!two)
            {
                int y = top;
                foreach (HomeCard c in cards)
                {
                    int h = c.Measure(w);
                    if (set) c.SetBounds(0, y, w, h);
                    y += h + gap;
                }
                return y - gap;
            }
            int cw = (w - gap) / 2;
            int h1 = Math.Max(cTenant.Measure(cw), cQuick.Measure(cw));
            int h2 = Math.Max(cLast.Measure(cw), cWaiting.Measure(cw));
            if (set)
            {
                cTenant.SetBounds(0, top, cw, h1);
                cQuick.SetBounds(cw + gap, top, w - cw - gap, h1);
                cLast.SetBounds(0, top + h1 + gap, cw, h2);
                cWaiting.SetBounds(cw + gap, top + h1 + gap, w - cw - gap, h2);
            }
            return top + h1 + gap + h2;
        }
    }
}
