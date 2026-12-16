namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Drawing.Drawing2D;
    using System.Windows.Forms;

    // The glyphs of the new layout that the rest of the window has no use for.
    static class ShellGlyphs
    {
        public const string Home = "", Forward = "";
    }

    // The sidebar of the new layout: the places, then the tools, and at the bottom Settings, Help and Fold.
    public sealed class ShellSidebar : FlatControl
    {
        sealed class Item
        {
            public string Id, Label, Glyph;
            public bool Bottom;
            public int Count = -1;
        }

        static Item I(string id, string label, string glyph, bool bottom)
        {
            Item i = new Item();
            i.Id = id;
            i.Label = label;
            i.Glyph = glyph;
            i.Bottom = bottom;
            return i;
        }

        readonly Item[] places =
        {
            I(ShellPlaces.Home, "Home", ShellGlyphs.Home, false),
            I(ShellPlaces.Compose, "Compose", Glyphs3.Edit, false),
            I(ShellPlaces.Devices, "Devices", Glyphs2.Device, false),
            I(ShellPlaces.Sent, "Sent", Glyphs3.Send, false),
            I(ShellPlaces.Activity, "Activity", Glyphs3.History, false),
        };

        readonly Item[] tools =
        {
            I(ShellTools.Test, "Test on this PC", Glyphs3.Play, false),
            I(ShellTools.Brands, "Brands", Glyphs2.Palette, false),
            I(ShellTools.Tenants, "Tenants", Glyphs3.Org, false),
        };

        readonly Item toolsRow = I(ShellTools.Tools, "Tools", Glyphs2.Apps, false);

        readonly Item[] bottom =
        {
            I(ShellPlaces.Settings, "Settings", Glyphs2.Settings, true),
            I(ShellTools.Help, "Help", Glyphs2.Help, true),
            I(ShellTools.Fold, "Fold to icons", Glyphs2.Back, true),
        };

        public static int OpenWidth { get { return Dpi.S(208); } }
        public static int FoldedWidth { get { return Dpi.S(56); } }

        readonly ToolTip tip = new ToolTip();
        List<Item> rows;
        Rectangle[] rects = new Rectangle[0];
        string selected = ShellPlaces.Home;
        int hot = -1, cursor, rowH = Dpi.S(40);
        bool folded, toolsCollapsed;
        public event Action<string> Picked;

        public ShellSidebar()
        {
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleName = "Main";
            Dock = DockStyle.Left;
            Width = OpenWidth;
            Relayout();
        }

        public bool Folded
        {
            get { return folded; }
            set
            {
                if (folded == value && Width == (value ? FoldedWidth : OpenWidth)) return;
                folded = value;
                Width = folded ? FoldedWidth : OpenWidth;
                Relayout();
                Invalidate();
            }
        }

        public string Selected
        {
            get { return selected; }
            set { if (selected == value) return; selected = value; Invalidate(); }
        }

        // A number beside Devices, Sent or Activity. Below 0 shows none.
        public void SetCount(string id, int count)
        {
            foreach (Item it in places) if (it.Id == id && it.Count != count) { it.Count = count; Invalidate(); }
        }

        public bool ToolsCollapsed { get { return toolsCollapsed; } }

        void BuildRows()
        {
            rows = new List<Item>(places);
            if (toolsCollapsed) rows.Add(toolsRow);
            else rows.AddRange(tools);
            rows.AddRange(bottom);
        }

        void Relayout()
        {
            int h;
            bool collapsed;
            SidebarFit.Fit(Height, Dpi.Scale, out h, out collapsed);
            rowH = Math.Max(Dpi.S(28), h);
            if (rows == null || collapsed != toolsCollapsed)
            {
                toolsCollapsed = collapsed;
                BuildRows();
            }
            rects = new Rectangle[rows.Count];
            int y = Dpi.S(14 + 28 + 14);
            int nb = 0, bi = 0;
            foreach (Item it in rows) if (it.Bottom) nb++;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].Bottom)
                {
                    rects[i] = RowAt(Height - Dpi.S(10) - (nb - bi) * rowH);
                    bi++;
                    continue;
                }
                if (!toolsCollapsed && i == places.Length) y += Dpi.S(26);
                rects[i] = RowAt(y);
                y += rowH;
            }
            if (cursor >= rows.Count) cursor = rows.Count - 1;
        }

        Rectangle RowAt(int top)
        {
            return new Rectangle(Dpi.S(8), top, Math.Max(0, Width - Dpi.S(16)), rowH - Dpi.S(4));
        }

        public Rectangle BoundsOf(string id)
        {
            for (int i = 0; i < rows.Count; i++) if (rows[i].Id == id) return rects[i];
            if (toolsCollapsed)
                foreach (Item t in tools) if (t.Id == id) return BoundsOf(ShellTools.Tools);
            return Rectangle.Empty;
        }

        int IndexAt(Point p)
        {
            for (int i = 0; i < rects.Length; i++) if (rects[i].Contains(p)) return i;
            return -1;
        }

        int SelectedIndex
        {
            get
            {
                for (int i = 0; i < rows.Count; i++) if (rows[i].Id == selected) return i;
                return -1;
            }
        }

        string LabelOf(int i)
        {
            return rows[i].Id == ShellTools.Fold && folded ? "Unfold" : rows[i].Label;
        }

        string NameOf(int i)
        {
            string hint = ShellKeys.Hint(rows[i].Id);
            string count = rows[i].Count >= 0 ? ", " + rows[i].Count : "";
            return LabelOf(i) + count + (hint.Length > 0 ? ", " + hint : "");
        }

        void Pick(int i)
        {
            if (i < 0 || i >= rows.Count) return;
            cursor = i;
            if (Picked != null) Picked(rows[i].Id);
        }

        protected override AccessibleObject CreateAccessibilityInstance()
        {
            PaintedAccessible a = new PaintedAccessible(this, AccessibleRole.List);
            a.Count = delegate { return rows.Count; };
            a.ItemName = NameOf;
            a.ItemBounds = delegate (int i) { return rects[i]; };
            a.ItemSelected = delegate (int i) { return rows[i].Id == selected; };
            a.Pick = Pick;
            a.FocusedItem = delegate { return cursor; };
            a.ValueText = delegate { int i = SelectedIndex; return i >= 0 ? rows[i].Label : ""; };
            return a;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Relayout();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(T.Bg);
            using (Pen p = new Pen(T.Divider)) g.DrawLine(p, Width - 1, 0, Width - 1, Height);
            bool icons = Fonts.Icons != null;
            int ms = Dpi.S(28);
            Draw.Mark(g, new RectangleF(folded ? (Width - ms) / 2f : Dpi.S(20), Dpi.S(14), ms, ms));
            if (!folded) Draw.Text(g, "NotifyVice", Fonts.Heading, new Rectangle(Dpi.S(20) + ms + Dpi.S(10), Dpi.S(14), Width - Dpi.S(20) - ms - Dpi.S(26), ms), T.Text, Draw.Line);
            if (!toolsCollapsed && rows.Count > places.Length)
            {
                Rectangle first = rects[places.Length];
                Rectangle lab = new Rectangle(Dpi.S(8), first.Y - Dpi.S(24), Width - Dpi.S(16), Dpi.S(22));
                if (folded)
                {
                    using (Pen p = new Pen(T.Divider)) g.DrawLine(p, lab.X + Dpi.S(10), lab.Bottom - Dpi.S(8), lab.Right - Dpi.S(10), lab.Bottom - Dpi.S(8));
                }
                else Draw.Text(g, "TOOLS", Fonts.SmallSemibold, new Rectangle(lab.X + Dpi.S(14), lab.Y, lab.Width - Dpi.S(14), lab.Height), T.Text3, Draw.Line);
            }
            for (int i = 0; i < rows.Count; i++)
            {
                Rectangle r = rects[i];
                Item it = rows[i];
                bool sel = it.Id == selected;
                if (sel)
                {
                    Shapes.Fill(g, r, Dpi.S(8), Theme.Mix(T.Bg, T.Accent, T.IsDark ? 0.22f : 0.13f));
                    Shapes.Fill(g, new RectangleF(r.X, r.Y + Dpi.S(10), Dpi.S(3), Math.Max(0, r.Height - Dpi.S(20))), 1.5f, T.Accent);
                }
                else if (i == hot) Shapes.Fill(g, r, Dpi.S(8), T.Hover);
                Color fg = sel ? T.Text : T.Text2;
                Font f = sel ? Fonts.UiSemibold : Fonts.Ui;
                string label = LabelOf(i);
                bool fold = it.Id == ShellTools.Fold;
                if (folded)
                {
                    if (fold) Draw.Text(g, "»", f, r, fg, Draw.Line | TextFormatFlags.HorizontalCenter);
                    else if (icons) Draw.Glyph(g, it.Glyph, r, sel ? T.Accent : fg);
                    else Draw.Text(g, label.Substring(0, 1), f, r, sel ? T.Accent : fg, Draw.Line | TextFormatFlags.HorizontalCenter);
                }
                else if (fold)
                {
                    Draw.Text(g, "« " + label, f, new Rectangle(r.X + Dpi.S(14), r.Y, r.Width - Dpi.S(20), r.Height), T.Text3, Draw.Line);
                }
                else
                {
                    int x = r.X + Dpi.S(14);
                    if (icons)
                    {
                        Draw.Glyph(g, it.Glyph, new Rectangle(x - Dpi.S(2), r.Y, Dpi.S(20), r.Height), sel ? T.Accent : fg);
                        x += Dpi.S(30);
                    }
                    int right = r.Right - Dpi.S(10);
                    if (it.Count >= 0)
                    {
                        string n = it.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
                        int nw = Draw.Measure(n, Fonts.Small).Width;
                        Draw.Text(g, n, T.Num(Fonts.Small), new Rectangle(right - nw, r.Y, nw + Dpi.S(2), r.Height), T.Text3, Draw.Line);
                        right -= nw + Dpi.S(8);
                    }
                    Draw.Text(g, label, f, new Rectangle(x, r.Y, Math.Max(0, right - x), r.Height), fg, Draw.Line);
                }
            }
            if (Focused && ShowFocusCues && cursor >= 0 && cursor < rects.Length) Shapes.Stroke(g, rects[cursor], Dpi.S(8), T.Text, 2f);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int i = IndexAt(e.Location);
            if (i != hot)
            {
                hot = i;
                Invalidate();
                string t = null;
                if (i >= 0)
                {
                    string hint = ShellKeys.Hint(rows[i].Id);
                    t = folded ? LabelOf(i) + (hint.Length > 0 ? " (" + hint + ")" : "") : hint.Length > 0 ? hint : null;
                }
                tip.SetToolTip(this, t);
            }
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
            if (e.Button == MouseButtons.Left) Pick(IndexAt(e.Location));
            base.OnMouseClick(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys k = keyData & Keys.KeyCode;
            return k == Keys.Up || k == Keys.Down || k == Keys.Enter || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Up) { MoveCursor(-1); e.Handled = true; }
            else if (e.KeyCode == Keys.Down) { MoveCursor(1); e.Handled = true; }
            else if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { Pick(cursor); e.Handled = true; }
            base.OnKeyDown(e);
        }

        // The arrow keys move the cursor; a screen reader hears the item it is on.
        void MoveCursor(int d)
        {
            cursor = Math.Max(0, Math.Min(rows.Count - 1, cursor + d));
            Invalidate();
            if (IsHandleCreated) AccessibilityNotifyClients(AccessibleEvents.Focus, cursor);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            int s = SelectedIndex;
            if (s >= 0) cursor = s;
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void Dispose(bool disposing)
        {
            if (disposing) tip.Dispose();
            base.Dispose(disposing);
        }
    }

    // The search field of the top bar. It is a button that opens the command palette.
    public sealed class ShellSearchBox : FlatControl
    {
        public const string Label = "Search, jump or act…";
        public const string KeyHint = "Ctrl K";

        public ShellSearchBox()
        {
            Height = Dpi.S(28);
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = "Search, jump or act (Ctrl+K)";
        }

        public static int NaturalWidth
        {
            get { return Dpi.S(34) + TextRenderer.MeasureText(Label, Fonts.Small, Size.Empty, TextFormatFlags.NoPadding).Width + Dpi.S(20) + KeyWidth; }
        }

        static int KeyWidth
        {
            get { return TextRenderer.MeasureText(KeyHint, Fonts.Small, Size.Empty, TextFormatFlags.NoPadding).Width + Dpi.S(12); }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : T.Bg);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            bool focus = Focused && ShowFocusCues;
            Shapes.Fill(g, r, Dpi.S(8), down ? T.Pressed : hover ? T.Hover : T.Field);
            Shapes.Stroke(g, r, Dpi.S(8), focus ? T.Accent : hover ? T.Text3 : T.FieldStroke, focus ? 1.5f : 1f);
            Magnifier(g, new PointF(Dpi.S(11), Height / 2f - Dpi.S(1)), Dpi.S(5), hover ? T.Text2 : T.Text3);
            bool keys = Width >= Dpi.S(150);
            int kw = keys ? KeyWidth : 0;
            if (Width >= Dpi.S(96))
            {
                string label = Width >= Dpi.S(190) ? Label : "Search";
                TextRenderer.DrawText(g, label, Fonts.Small, new Rectangle(Dpi.S(26), 0, Math.Max(0, Width - Dpi.S(26) - kw - Dpi.S(14)), Height), T.Text3, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            }
            if (keys)
            {
                RectangleF k = new RectangleF(Width - kw - Dpi.S(7) + 0.5f, Height / 2f - Dpi.S(9) + 0.5f, kw - 1f, Dpi.S(18) - 1f);
                Shapes.Stroke(g, k, Dpi.S(5), T.Divider, 1f);
                TextRenderer.DrawText(g, KeyHint, Fonts.Small, Rectangle.Round(k), T.Text3, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }

        public static void Magnifier(Graphics g, PointF c, float rad, Color color)
        {
            GraphicsState st = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(color, 1.5f))
            {
                p.EndCap = LineCap.Round;
                g.DrawEllipse(p, c.X - rad, c.Y - rad, rad * 2, rad * 2);
                float d = rad * 0.72f;
                g.DrawLine(p, c.X + d, c.Y + d, c.X + rad * 1.55f, c.Y + rad * 1.55f);
            }
            g.Restore(st);
        }
    }

    // Where you are, in the top bar: tenant, page and the selected message. A click on the tenant part says so.
    public sealed class ShellCrumb : FlatControl
    {
        List<string> parts = new List<string>();
        int shown = 3;
        int headWidth;
        public event EventHandler TenantClicked;

        public ShellCrumb()
        {
            Height = Dpi.S(32);
            TabStop = false;
            SetStyle(ControlStyles.Selectable, false);
            AccessibleRole = AccessibleRole.StaticText;
            AccessibleName = "Where you are";
        }

        public void SetParts(List<string> list, int visible)
        {
            list = list ?? new List<string>();
            string a = Breadcrumb.Text(parts, shown), b = Breadcrumb.Text(list, visible);
            parts = list;
            shown = visible;
            if (a == b && headWidth > 0) return;
            AccessibleDescription = b;
            Invalidate();
        }

        // The parts that show: the last ones.
        List<string> Shown()
        {
            int n = Math.Max(1, Math.Min(shown, parts.Count));
            List<string> l = new List<string>();
            for (int i = parts.Count - n; i < parts.Count; i++) if (i >= 0) l.Add(parts[i]);
            return l;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : T.Bg);
            List<string> p = Shown();
            headWidth = 0;
            if (p.Count == 0) return;
            string last = p[p.Count - 1];
            int lastW = Math.Min(Draw.Measure(last, Fonts.UiSemibold).Width + Dpi.S(2), Math.Max(Dpi.S(60), Width * 2 / 3));
            if (p.Count == 1) lastW = Width;
            int headW = 0;
            if (p.Count > 1)
            {
                string head = string.Join(Breadcrumb.Separator, p.GetRange(0, p.Count - 1).ToArray()) + Breadcrumb.Separator;
                headW = Math.Min(Draw.Measure(head, Fonts.Ui).Width + Dpi.S(2), Math.Max(0, Width - lastW));
                Draw.Text(g, head, Fonts.Ui, new Rectangle(0, 0, headW, Height), hover ? T.Text : T.Text3, Draw.Line);
            }
            headWidth = headW;
            Draw.Text(g, last, Fonts.UiSemibold, new Rectangle(headW, 0, Math.Max(0, Width - headW), Height), T.Text, Draw.Line);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Cursor = e.X < headWidth ? Cursors.Hand : Cursors.Default;
            base.OnMouseMove(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.X < headWidth && TenantClicked != null) TenantClicked(this, EventArgs.Empty);
            base.OnMouseClick(e);
        }
    }

    // The bar over every page of the new layout: Back and Forward, where you are, search, Refresh and the theme.
    public sealed class ShellTopBar : Panel, IThemed
    {
        public readonly FlatButton Back = new FlatButton("", Glyphs2.Back);
        public readonly FlatButton Forward = new FlatButton("", ShellGlyphs.Forward);
        public readonly ShellCrumb Crumb = new ShellCrumb();
        public readonly ShellSearchBox Search = new ShellSearchBox();
        public readonly FlatButton RefreshButton = new FlatButton("", Glyphs.Refresh);
        public readonly FlatButton ThemeButton = new FlatButton("", Glyphs.Theme);
        readonly ToolTip tip = new ToolTip();
        List<string> parts = new List<string>();
        Theme theme = Theme.Light();

        public ShellTopBar()
        {
            Dock = DockStyle.Top;
            Height = Dpi.S(52);
            DoubleBuffered = true;
            AccessibleName = "Top bar";
            if (Fonts.Icons == null)
            {
                Back.Text = "‹";
                Forward.Text = "›";
                RefreshButton.Text = "Refresh";
                ThemeButton.Text = "Theme";
            }
            foreach (FlatButton b in new FlatButton[] { Back, Forward, RefreshButton, ThemeButton }) { b.Compact = true; b.AutoWidth(); }
            Back.AccessibleName = "Back";
            Forward.AccessibleName = "Forward";
            RefreshButton.AccessibleName = "Refresh";
            ThemeButton.AccessibleName = "Change the theme";
            tip.SetToolTip(Back, "Back (Alt+Left, or the mouse back button)");
            tip.SetToolTip(Forward, "Forward (Alt+Right)");
            tip.SetToolTip(RefreshButton, "Read devices and sent messages again (F5)");
            tip.SetToolTip(ThemeButton, "Change the theme");
            tip.SetToolTip(Search, "Search, jump or act (Ctrl+K)");
            Controls.Add(Back);
            Controls.Add(Forward);
            Controls.Add(Crumb);
            Controls.Add(Search);
            Controls.Add(RefreshButton);
            Controls.Add(ThemeButton);
            Place();
        }

        public void SetCrumb(List<string> list)
        {
            parts = list ?? new List<string>();
            Place();
        }

        public void SetNav(bool canBack, bool canForward)
        {
            Back.Enabled = canBack;
            Forward.Enabled = canForward;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Place();
        }

        // The search shrinks first, then the breadcrumb loses its first parts, then the theme button goes.
        void Place()
        {
            if (Search == null || ThemeButton == null) return;
            int pad = Dpi.S(16), gap = Dpi.S(8), h = Dpi.S(32), y = (Height - h) / 2;
            int mode = TopBarFit.Mode(Width, Dpi.Scale);
            int x = pad;
            Back.SetBounds(x, (Height - Back.Height) / 2, Back.Width, Back.Height);
            x = Back.Right + Dpi.S(2);
            Forward.SetBounds(x, (Height - Forward.Height) / 2, Forward.Width, Forward.Height);
            x = Forward.Right + gap + Dpi.S(4);
            int right = Width - pad;
            bool showTheme = TopBarFit.ShowTheme(mode);
            ThemeButton.Visible = showTheme;
            if (showTheme)
            {
                ThemeButton.SetBounds(right - ThemeButton.Width, (Height - ThemeButton.Height) / 2, ThemeButton.Width, ThemeButton.Height);
                right = ThemeButton.Left - Dpi.S(2);
            }
            RefreshButton.SetBounds(right - RefreshButton.Width, (Height - RefreshButton.Height) / 2, RefreshButton.Width, RefreshButton.Height);
            right = RefreshButton.Left - gap;
            int sw = mode == TopBarFit.Tight ? Dpi.S(40) : mode == TopBarFit.Compact ? Dpi.S(190) : Math.Min(Dpi.S(340), ShellSearchBox.NaturalWidth);
            sw = Math.Max(Dpi.S(40), Math.Min(sw, right - x - Dpi.S(80)));
            Search.SetBounds(right - sw, (Height - Dpi.S(28)) / 2, sw, Dpi.S(28));
            right = Search.Left - gap;
            Crumb.SetBounds(x, y, Math.Max(0, right - x), h);
            Crumb.SetParts(parts, TopBarFit.CrumbParts(mode, parts.Count));
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(theme.Bg);
            using (Pen p = new Pen(theme.Divider)) g.DrawLine(p, 0, Height - 1, Width, Height - 1);
        }

        public void ApplyTheme(Theme t)
        {
            theme = t;
            BackColor = t.Bg;
            ForeColor = t.Text;
            foreach (Control c in Controls) { IThemed th = c as IThemed; if (th != null) th.ApplyTheme(t); }
            Invalidate(true);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) tip.Dispose();
            base.Dispose(disposing);
        }
    }

    // The title of a page of the new layout and one line under it, and a link at the right when the page has one.
    public sealed class PageHead : FlatControl
    {
        string title = "", sub = "";
        readonly FlatButton action = new FlatButton("", null);
        Action onAction;

        public PageHead()
        {
            Dock = DockStyle.Top;
            Height = Dpi.S(64);
            TabStop = false;
            SetStyle(ControlStyles.Selectable, false);
            AccessibleRole = AccessibleRole.StaticText;
            action.Visible = false;
            action.Compact = true;
            action.Click += Safe.Wrap(delegate { if (onAction != null) onAction(); });
            Controls.Add(action);
        }

        public void Set(string heading, string subtitle)
        {
            heading = heading ?? "";
            subtitle = subtitle ?? "";
            if (heading == title && subtitle == sub) return;
            title = heading;
            sub = subtitle;
            AccessibleName = title + (sub.Length > 0 ? ". " + sub : "");
            Invalidate();
        }

        // A button at the right, such as Classic layout on Home. Null text takes it away.
        public void SetAction(string text, Action click)
        {
            onAction = click;
            action.Visible = !string.IsNullOrEmpty(text) && click != null;
            if (action.Visible)
            {
                action.Text = text;
                action.AutoWidth();
            }
            PlaceAction();
        }

        void PlaceAction()
        {
            action.Location = new Point(Math.Max(0, Width - action.Width - Dpi.S(4)), Dpi.S(14));
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            PlaceAction();
        }

        public override void ApplyTheme(Theme t)
        {
            base.ApplyTheme(t);
            action.ApplyTheme(t);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(T.Bg);
            int pad = Dpi.S(4);
            int right = action.Visible ? action.Left - Dpi.S(8) : Width - pad;
            Draw.Text(g, title, Fonts.Display, new Rectangle(pad, Dpi.S(8), Math.Max(0, right - pad), Dpi.S(32)), T.Text, Draw.Line);
            Draw.Text(g, sub, Fonts.Small, new Rectangle(pad, Dpi.S(40), Math.Max(0, right - pad), Dpi.S(18)), T.Text3, Draw.Line);
        }
    }

    // The panel that holds the pages of the new layout. It follows the theme.
    sealed class ShellSurface : Panel, IThemed
    {
        public void ApplyTheme(Theme t)
        {
            BackColor = t.Bg;
            ForeColor = t.Text;
        }
    }
}
