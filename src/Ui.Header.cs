namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Globalization;
    using System.Windows.Forms;

    // The header of the main window with Back, Forward, Start and Help, and Back/Forward through the places of the window.
    public sealed partial class MainForm
    {
        // Glyphs the header needs that the shared sets do not have.
        const string GlyphForward = "";
        const string GlyphHome = "";

        const int WmAppCommand = 0x0319;

        FlatButton bBack, bForward, bStart, bHelp, bMore;
        FlatButton[] foldOrder;
        readonly NavHistory nav = new NavHistory();
        bool navigating, fitting;
        // The tab of the last run, read before anything can overwrite it.
        string savedTab;

        // Called once from BuildHeader, after the other toolbar buttons are made.
        partial void BuildHeaderV3()
        {
            savedTab = Prefs.Get("LastTab", "");
            bBack = Button("", Glyphs2.Back, delegate { GoBack(); });
            bForward = Button("", GlyphForward, delegate { GoForward(); });
            bStart = Button("Start", GlyphHome, delegate { ShowWelcome(); });
            bHelp = Button("", Glyphs2.Help, delegate { OpenHelpMenu(bHelp); });
            bMore = Button("More", null, delegate { MoreMenu().Show(bMore, new Point(bMore.Width, bMore.Height), ToolStripDropDownDirection.BelowLeft); });
            if (Fonts.Icons == null)
            {
                bBack.Text = "Back";
                bForward.Text = "Forward";
                bHelp.Text = "Help";
            }
            Tip(bBack, "Back (Alt+Left)");
            Tip(bForward, "Forward (Alt+Right)");
            Tip(bStart, "Start page: write a message, test it, or look around (Alt+Home)");
            Tip(bHelp, "Help, what's new, keyboard shortcuts, report a problem, About NotifyVice (F1)");
            Tip(bMore, "More: the buttons that do not fit in the window");
            bBack.Enabled = false;
            bForward.Enabled = false;
            bMore.Visible = false;
            foreach (FlatButton b in new FlatButton[] { bBack, bForward, bStart, bHelp, bMore }) b.Margin = new Padding(Dpi.S(2), 0, 0, 0);
            toolbar.Controls.Add(bBack);
            toolbar.Controls.Add(bForward);
            toolbar.Controls.Add(bStart);
            toolbar.Controls.Add(bMore);
            toolbar.Controls.Add(bHelp);
            toolbar.Controls.SetChildIndex(bBack, 0);
            toolbar.Controls.SetChildIndex(bForward, 1);
            toolbar.Controls.SetChildIndex(bStart, 2);
            toolbar.Controls.SetChildIndex(bMore, toolbar.Controls.GetChildIndex(bSettings));
            toolbar.Controls.SetChildIndex(bHelp, toolbar.Controls.GetChildIndex(bSettings) + 1);

            // Refresh and Theme fold first. Tenant goes last. Back, Forward, Start, Settings and Help stay.
            foldOrder = new FlatButton[] { bRefresh, bTheme, bTenant };
            header.Layout += delegate { FitHeader(); };
            foreach (Control c in toolbar.Controls) c.SizeChanged += delegate { FitHeader(); };
            Shown += delegate { FitHeader(); };
            subtitle.AutoSize = false;
            subtitle.AutoEllipsis = true;
            subtitle.Height = Fonts.Small.Height + Dpi.S(4);

            // The history follows the tab and the message that is selected on Sent.
            tabs.SelectedChanged += delegate { Remember(); };
            messages.SelectionChanged += delegate { if (tabs.Selected == TabSent && messages.Current != null) Remember(); };
            Remember();
            FitHeader();
        }

        static int Taken(Control b)
        {
            return b.Width + b.Margin.Horizontal;
        }

        // The buttons that do not fit go into the More menu, so the title is never covered.
        void FitHeader()
        {
            if (fitting || bMore == null || foldOrder == null || header.ClientSize.Width <= 0) return;
            fitting = true;
            try
            {
                int titleW = TextRenderer.MeasureText(title.Text, title.Font).Width;
                int room = header.ClientSize.Width - title.Left - titleW - Dpi.S(28) - toolbar.Padding.Horizontal;
                List<Control> items = new List<Control>();
                foreach (Control c in toolbar.Controls) if (c != bMore) items.Add(c);
                int[] widths = new int[items.Count];
                for (int i = 0; i < widths.Length; i++) widths[i] = Taken(items[i]);
                int[] order = new int[foldOrder.Length];
                for (int i = 0; i < order.Length; i++) order[i] = items.IndexOf(foldOrder[i]);
                bool[] hidden = NarrowFit.Hidden(widths, order, Taken(bMore), room);
                bool any = false;
                foreach (bool h in hidden) any |= h;
                toolbar.SuspendLayout();
                bMore.Visible = any;
                for (int i = 0; i < items.Count; i++) items[i].Visible = !hidden[i];
                toolbar.ResumeLayout(true);
                // A folded button keeps the place of More, so a menu it opens drops from there.
                foreach (Control c in items) if (!c.Visible) c.Location = bMore.Location;
                subtitle.Width = Math.Max(Dpi.S(40), header.ClientSize.Width - subtitle.Left - Dpi.S(16));
            }
            finally { fitting = false; }
        }

        ContextMenuStrip MoreMenu()
        {
            ContextMenuStrip m = Menus.New(theme);
            foreach (Control c in toolbar.Controls)
            {
                FlatButton b = c as FlatButton;
                if (b == null || b == bMore || b.Visible || Array.IndexOf(foldOrder, b) < 0) continue;
                FlatButton button = b;
                string text = string.IsNullOrEmpty(b.Text) ? tips.GetToolTip(b) : b.Text;
                if (b == bTenant) text = "Tenant: " + b.Text;
                Menus.Add(m, text, delegate { button.PerformClick(); });
            }
            return m;
        }

        // ---------- back and forward ----------

        // Writes down where the window is now: the tab, and the selected message on Sent. Also keeps the last tab.
        partial void Remember()
        {
            Prefs.Set("LastTab", tabs.Selected.ToString(CultureInfo.InvariantCulture));
            if (navigating) return;
            Sent cur = tabs.Selected == TabSent ? messages.Current : null;
            nav.Push(new NavEntry(tabs.Selected, cur != null ? cur.ScriptId : null));
            UpdateNav();
        }

        // The tab of the last run. Call it once after the first read, before the window is used.
        void RestoreLastTab()
        {
            int tab;
            if (!int.TryParse(savedTab ?? "", NumberStyles.None, CultureInfo.InvariantCulture, out tab)) return;
            if (tab < 0 || tab >= views.Length || tab == tabs.Selected) return;
            tabs.Selected = tab;
        }

        void UpdateNav()
        {
            ShellNav(nav.CanBack, nav.CanForward);
            if (bBack == null) return;
            bBack.Enabled = nav.CanBack;
            bForward.Enabled = nav.CanForward;
        }

        partial void GoBack()
        {
            if (!nav.CanBack) return;
            Go(nav.Back());
            Count("back");
        }

        partial void GoForward()
        {
            if (!nav.CanForward) return;
            Go(nav.Forward());
            Count("forward");
        }

        void Go(NavEntry e)
        {
            if (e == null) return;
            navigating = true;
            try
            {
                CloseWelcome();
                tabs.Selected = e.Tab;
                if (e.ScriptId != null)
                {
                    foreach (Sent s in messages.Rows)
                    {
                        if (s.ScriptId != e.ScriptId) continue;
                        messages.Select(s);
                        break;
                    }
                }
                Prefs.Set("LastTab", tabs.Selected.ToString(CultureInfo.InvariantCulture));
            }
            finally { navigating = false; }
            UpdateNav();
        }

        // Alt+Left, Alt+Right and Alt+Home. The key handler of the window calls this and returns true when it did.
        bool HandleNavKey(Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Alt | Keys.Left: GoBack(); return true;
                case Keys.Alt | Keys.Right: GoForward(); return true;
                case Keys.Alt | Keys.Home: ShowWelcome(); return true;
            }
            return false;
        }

        // The mouse buttons Back and Forward reach the window as app commands, whichever control was under the pointer.
        protected override void WndProc(ref System.Windows.Forms.Message m)
        {
            if (m.Msg == WmAppCommand)
            {
                int cmd = (int)(((long)m.LParam >> 16) & 0xFFF);
                // 1 is browser back, 2 is browser forward.
                if (cmd == 1 || cmd == 2)
                {
                    try { if (cmd == 1) GoBack(); else GoForward(); }
                    catch (Exception ex) { Safe.Report(ex); }
                    m.Result = (IntPtr)1;
                    return;
                }
            }
            base.WndProc(ref m);
        }
    }
}
