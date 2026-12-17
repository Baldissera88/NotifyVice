namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Windows.Forms;

    // What the start options say about the layout, set before the window is made.
    public static class ShellHostStart
    {
        // --layout: "new", "classic" or null.
        public static string Cli;
        // --fold: start with the sidebar folded, unless the user saved a choice.
        public static bool Fold;
        // --shot: a screenshot run. It fixes the layout of --layout over a policy and shows no motion.
        public static bool Shot;
    }

    // The new layout: one window, one set of state, two chromes. The classic header and tabs are hidden and the sidebar
    // and the top bar show. The views of Compose, Devices, Sent and Activity are the same controls, moved into the
    // page area, so nothing is read again when the layout changes.
    public sealed partial class MainForm
    {
        ShellSidebar shellSidebar;
        ShellTopBar shellTop;
        ShellSurface shellPanel;
        PageHead shellHead;
        HomePage shellHome;
        ShellContext shellCtx;
        System.Windows.Forms.Timer shellTimer;
        bool shellNew, shellBuilt, shellHomeShown, shellNarrowOpen;
        Padding shellOldPadding;

        // The layout the window shows now: "new" or "classic". For the hooks of the window.
        string LayoutNow()
        {
            return shellNew ? LayoutChoice.New : LayoutChoice.Classic;
        }

        static string ShellPolicy()
        {
            return LayoutChoice.FromPolicy(NotifyPolicy.Live);
        }

        // At start: the policy, --layout, the saved choice. Nothing is saved here.
        partial void ApplyStartLayout()
        {
            string choice = LayoutChoice.Resolve(ShellPolicy(), Prefs.Get(LayoutChoice.PrefKey, null), ShellHostStart.Cli, ShellHostStart.Shot);
            if (choice == LayoutChoice.New) ShellApply(true, ShellPlaces.Home);
        }

        // A change the user asked for: "new" or "classic". The choice is saved, unless a policy fixes the layout.
        partial void SwitchLayout(string layout)
        {
            string want = LayoutChoice.Normalized(layout);
            if (want == null) return;
            if (!LayoutChoice.CanSwitch(ShellPolicy()))
            {
                Status("Your organization sets the layout.");
                return;
            }
            Prefs.Set(LayoutChoice.PrefKey, want);
            bool toNew = want == LayoutChoice.New;
            if (toNew == shellNew) return;
            ShellApply(toNew, null);
            if (toNew) Count("layout_new");
            else Count("layout_classic");
            Status(toNew ? "The new layout. Go back from Home, the Help menu or the command palette." : "The classic layout.");
        }

        // ---------- building ----------

        void ShellBuild()
        {
            if (shellBuilt) return;
            shellBuilt = true;
            shellCtx = new ShellContext();
            shellCtx.Theme = delegate { return theme; };
            shellCtx.Home = ShellHomeModel;
            shellCtx.Go = delegate (string id) { ShellGo(id); };
            shellCtx.Status = delegate (string text) { Status(text); };
            shellCtx.Run = ShellRun;
            shellCtx.OpenMessage = ShellOpenMessage;

            shellPanel = new ShellSurface();
            shellPanel.Dock = DockStyle.Fill;
            shellPanel.Visible = false;
            shellPanel.Padding = new Padding(Dpi.S(20), Dpi.S(4), Dpi.S(20), Dpi.S(8));
            shellHome = new HomePage();
            shellHome.VersionCard = NewVersionCard();
            shellHome.Visible = false;
            shellHead = new PageHead();
            shellPanel.Controls.Add(shellHome);
            shellPanel.Controls.Add(shellHead);
            content.Controls.Add(shellPanel);

            shellSidebar = new ShellSidebar();
            shellSidebar.Visible = false;
            shellTop = new ShellTopBar();
            shellTop.Visible = false;
            // Added last, so they are docked first: the sidebar on the full height, the top bar right of it.
            Controls.Add(shellTop);
            Controls.Add(shellSidebar);
            themed.Add(shellPanel);
            themed.Add(shellHead);
            themed.Add(shellHome);
            themed.Add(shellSidebar);
            themed.Add(shellTop);

            shellSidebar.Picked += delegate (string id) { Safe.Run(delegate { ShellPicked(id); }); };
            shellTop.Back.Click += Safe.Wrap(delegate { GoBack(); });
            shellTop.Forward.Click += Safe.Wrap(delegate { GoForward(); });
            shellTop.Search.Click += Safe.Wrap(delegate { OpenPalette(); });
            shellTop.RefreshButton.Click += Safe.Wrap(delegate { Reload(); });
            shellTop.ThemeButton.Click += Safe.Wrap(delegate { CycleTheme(); });
            shellTop.Crumb.TenantClicked += Safe.Wrap(delegate { ShellTenantMenu(shellTop.Crumb, new Point(0, shellTop.Crumb.Height)); });

            tabs.SelectedChanged += delegate { Safe.Run(ShellTabChanged); };
            messages.SelectionChanged += delegate { if (shellNew) Safe.Run(ShellSync); };
            Resize += delegate { if (shellNew) Safe.Run(ShellFit); };
            shellTimer = new System.Windows.Forms.Timer();
            shellTimer.Interval = 600;
            shellTimer.Tick += delegate { if (shellNew && !IsDisposed) Safe.Run(ShellTick); };
            Disposed += delegate { shellTimer.Dispose(); };
        }

        // Shows the new layout (place: the page to show) or the classic one (toNew false).
        void ShellApply(bool toNew, string place)
        {
            if (toNew)
            {
                ShellBuild();
                if (shellNew) return;
                SuspendLayout();
                try
                {
                    shellNew = true;
                    header.Visible = false;
                    tabs.Visible = false;
                    shellOldPadding = content.Padding;
                    content.Padding = Padding.Empty;
                    foreach (Control v in views)
                    {
                        content.Controls.Remove(v);
                        shellPanel.Controls.Add(v);
                    }
                    shellPanel.Controls.SetChildIndex(shellHead, shellPanel.Controls.Count - 1);
                    shellPanel.Visible = true;
                    shellSidebar.Visible = true;
                    shellTop.Visible = true;
                    // The last two of the form, so they dock first: the sidebar on the full height, the top bar right of it.
                    Controls.SetChildIndex(shellTop, Controls.Count - 1);
                    Controls.SetChildIndex(shellSidebar, Controls.Count - 1);
                }
                finally { ResumeLayout(true); }
                Theme t = theme ?? Theme.Named(Theme.SavedName());
                foreach (IThemed x in new IThemed[] { shellPanel, shellHead, shellHome, shellSidebar, shellTop }) x.ApplyTheme(t);
                shellTimer.Start();
                ShellFit();
                shellHomeShown = false;
                if (place == ShellPlaces.Home) ShellShowHome();
                else ShellSync();
            }
            else
            {
                if (!shellNew) return;
                SuspendLayout();
                try
                {
                    shellNew = false;
                    shellTimer.Stop();
                    shellHomeShown = false;
                    shellHome.Visible = false;
                    shellHome.Deactivate();
                    shellSidebar.Visible = false;
                    shellTop.Visible = false;
                    shellPanel.Visible = false;
                    foreach (Control v in views)
                    {
                        shellPanel.Controls.Remove(v);
                        content.Controls.Add(v);
                    }
                    content.Padding = shellOldPadding;
                    header.Visible = true;
                    tabs.Visible = true;
                }
                finally { ResumeLayout(true); }
                ShowView();
            }
            Invalidate(true);
        }

        // ---------- places ----------

        // The place on screen now.
        string ShellPlace()
        {
            if (shellHomeShown) return ShellPlaces.Home;
            return ShellPlaces.PlaceOfTab(tabs.Selected) ?? ShellPlaces.Compose;
        }

        // A place by its id, in either layout. Home exists in the new layout only.
        void ShellGo(string id)
        {
            if (!ShellPlaces.Is(id)) return;
            if (id == ShellPlaces.Settings) { OpenSettings(); return; }
            if (!shellNew)
            {
                int t = ShellPlaces.TabOf(id);
                if (t >= 0) tabs.Selected = t;
                return;
            }
            Count(PageCounter(id));
            if (id == ShellPlaces.Home) { ShellShowHome(); return; }
            int tab = ShellPlaces.TabOf(id);
            if (shellHomeShown)
            {
                shellHomeShown = false;
                shellHome.Visible = false;
                shellHome.Deactivate();
            }
            if (tabs.Selected == tab) ShowView();
            else tabs.Selected = tab;
            ShellSync();
        }

        static string PageCounter(string id)
        {
            switch (id)
            {
                case ShellPlaces.Home: return "page_home";
                case ShellPlaces.Compose: return "page_compose";
                case ShellPlaces.Devices: return "page_devices";
                case ShellPlaces.Sent: return "page_sent";
                case ShellPlaces.Activity: return "page_activity";
                default: return "";
            }
        }

        void ShellShowHome()
        {
            shellHomeShown = true;
            foreach (Control v in views) v.Visible = false;
            shellHome.Visible = true;
            shellHome.BringToFront();
            shellHome.Activate(shellCtx, null);
            ShellSync();
        }

        // Something other than the sidebar changed the tab, such as Send showing Sent: Home steps aside.
        void ShellTabChanged()
        {
            if (!shellNew) return;
            if (shellHomeShown)
            {
                shellHomeShown = false;
                shellHome.Visible = false;
                shellHome.Deactivate();
            }
            ShellSync();
        }

        // After a message is opened from Home or the palette: Sent, with the message selected.
        void ShellOpenMessage(string scriptId)
        {
            Sent found = null;
            foreach (Sent s in sent) if (s.ScriptId == scriptId) found = s;
            ShellGo(ShellPlaces.Sent);
            if (found != null) messages.Select(found);
        }

        HomeModel ShellHomeModel()
        {
            ITenantApi a = Api;
            return HomeModel.Build(tenant != null ? tenant.Label : null, a != null ? a.Account : "", a != null, demo, allDevices != null ? allDevices.Count : -1, sent, DateTime.UtcNow);
        }

        // A command of a page: what the buttons of Home ask for.
        void ShellRun(string command)
        {
            switch (command)
            {
                case ShellCommands.Write:
                    ShellGo(ShellPlaces.Compose);
                    tTitle.Focus();
                    break;
                case ShellCommands.Test:
                    ShellGo(ShellPlaces.Compose);
                    TestHere();
                    break;
                case ShellCommands.Look: LookAround(); break;
                case ShellCommands.SignIn: SignIn(); break;
                case ShellCommands.AddTenant: AddOrManageTenants(); break;
                case ShellCommands.Refresh: Reload(); break;
                case ShellCommands.Classic: SwitchLayout(LayoutChoice.Classic); break;
            }
        }

        // The row of the sidebar that was picked.
        void ShellPicked(string id)
        {
            if (ShellPlaces.Is(id)) { ShellGo(id); return; }
            Rectangle r = shellSidebar.BoundsOf(id);
            Point at = new Point(r.Right + Dpi.S(4), r.Top);
            switch (id)
            {
                case ShellTools.Test: ShellRun(ShellCommands.Test); break;
                case ShellTools.Brands: ManageBrands(); break;
                case ShellTools.Tenants: ShellTenantMenu(shellSidebar, at); break;
                case ShellTools.Tools: ShellToolsMenu(at); break;
                case ShellTools.Help: ShellHelp(at); break;
                case ShellTools.Fold: ShellToggleFold(); break;
            }
        }

        void ShellToolsMenu(Point at)
        {
            ContextMenuStrip m = Menus.New(theme);
            Menus.Add(m, "Test on this PC", delegate { ShellRun(ShellCommands.Test); });
            Menus.Add(m, "Brands", delegate { ManageBrands(); });
            Menus.Add(m, "Tenants", delegate { ShellTenantMenu(shellSidebar, at); });
            m.Show(shellSidebar, at);
        }

        // Help opens from a small anchor at the Help row, because the sidebar is taller than any menu.
        Control shellHelpAnchor;

        void ShellHelp(Point at)
        {
            if (shellHelpAnchor == null)
            {
                shellHelpAnchor = new Panel();
                shellHelpAnchor.Size = new Size(1, 1);
                shellHelpAnchor.TabStop = false;
                Controls.Add(shellHelpAnchor);
            }
            shellHelpAnchor.BackColor = theme.Bg;
            Point p = PointToClient(shellSidebar.PointToScreen(at));
            shellHelpAnchor.Location = p;
            shellHelpAnchor.Visible = true;
            shellHelpAnchor.BringToFront();
            OpenHelpMenu(shellHelpAnchor);
        }

        // The tenant menu of the header, for the places the new layout has: Tenants in the sidebar and the breadcrumb.
        void ShellTenantMenu(Control anchor, Point at)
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
                else Menus.Add(m, "Sign out of " + tenant.Label, delegate { ShellSignOut(); });
            }
            if (!demo) Menus.Add(m, "Add tenant…", delegate { AddTenant(); });
            if (!demo) Menus.Add(m, "Manage tenants…", delegate { ManageTenants(); });
            m.Show(anchor, at);
        }

        void ShellSignOut()
        {
            if (tenant == null) return;
            string label = tenant.Label;
            sessions.Remove(tenant.Key);
            Use(tenant);
            Status("Signed out of " + label + ".");
        }

        // ---------- the sidebar ----------

        bool ShellFoldSaved()
        {
            return Prefs.Get("ShellFold", null) != null ? Prefs.GetBool("ShellFold", false) : ShellHostStart.Fold;
        }

        // Narrower than 1000 px, the sidebar folds by itself. Wider, it follows the saved choice.
        void ShellFit()
        {
            if (shellSidebar == null || !shellNew) return;
            shellSidebar.Folded = ShellFold.ShouldFold(ClientSize.Width, ShellFoldSaved(), Dpi.Scale, shellNarrowOpen);
        }

        // Ctrl+B and Fold to icons work at every width: in a narrow window they open or close the folded sidebar for this
        // session, in a wide one they change the saved choice.
        void ShellToggleFold()
        {
            if (!shellNew) return;
            if (ShellFold.IsNarrow(ClientSize.Width, Dpi.Scale)) shellNarrowOpen = !shellNarrowOpen;
            else Prefs.SetBool("ShellFold", !shellSidebar.Folded);
            ShellFit();
            Count("sidebar_fold");
        }

        // The window knows about Back and Forward only through Header: it tells the bar what is possible.
        void ShellNav(bool canBack, bool canForward)
        {
            if (shellTop != null) shellTop.SetNav(canBack, canForward);
        }

        void ShellTick()
        {
            ShellFit();
            ShellSync();
            if (shellHomeShown) shellHome.DataChanged();
        }

        // The sidebar, the top bar and the title of the page follow what the window shows.
        void ShellSync()
        {
            if (!shellNew || shellSidebar == null) return;
            string place = ShellPlace();
            shellSidebar.Selected = place;
            shellSidebar.SetCount(ShellPlaces.Devices, allDevices != null ? allDevices.Count : -1);
            shellSidebar.SetCount(ShellPlaces.Sent, Api != null ? sent.Count : -1);
            shellSidebar.SetCount(ShellPlaces.Activity, activities.Count > 0 ? activities.Count : -1);
            Sent cur = messages.Current;
            shellTop.SetCrumb(Breadcrumb.For(tenant != null ? tenant.Label : null, place, cur != null ? cur.Title : null));
            shellTop.RefreshButton.Enabled = Api != null && !busy;
            shellHead.Set(ShellPlaces.Label(place), ShellSubtitle(place));
            shellHead.SetAction(place == ShellPlaces.Home && LayoutChoice.CanSwitch(ShellPolicy()) ? "Classic layout" : null, delegate { SwitchLayout(LayoutChoice.Classic); });
        }

        string ShellSubtitle(string place)
        {
            string label = tenant != null ? tenant.Label : null;
            switch (place)
            {
                case ShellPlaces.Home:
                    if (tenant == null) return "Add a tenant to send messages. You can already write a message and test it on this PC.";
                    return label + (Api == null ? " · not signed in" : demo ? " · made-up data" : " · signed in");
                case ShellPlaces.Compose:
                    return "Write the message, choose who gets it, then send it.";
                case ShellPlaces.Devices:
                    if (tenant == null) return "Add a tenant to see its devices.";
                    return allDevices != null ? Txt.Plural(allDevices.Count, "Windows device", "Windows devices") + " in " + label : "Sign in to see the Windows devices of " + label + ".";
                case ShellPlaces.Sent:
                    if (tenant == null) return "Add a tenant to see the messages sent from it.";
                    return Api != null ? Txt.Plural(sent.Count, "message", "messages") + " sent from NotifyVice in " + label : "Sign in to see the messages sent from " + label + ".";
                case ShellPlaces.Activity:
                    return "What was created, sent and deleted in this session.";
                default:
                    return "";
            }
        }

        // ---------- keys ----------

        // The keys of the shell and the command palette. ProcessCmdKey asks this first and stops when it says true.
        bool ShellKey(Keys keyData)
        {
            int k = (int)keyData;
            if (palette != null && palette.IsOpen)
            {
                switch (keyData)
                {
                    case Keys.Control | Keys.K:
                    case Keys.Control | Keys.P:
                    case Keys.Escape:
                        palette.Dismiss();
                        return true;
                    case Keys.Tab: palette.MoveBy(1); return true;
                    case Keys.Shift | Keys.Tab: palette.MoveBy(-1); return true;
                }
                // The shortcuts of the window do nothing under an open palette.
                return ShellKeys.PlaceOf(k) != null || ShellKeys.IsFold(k) || PaletteSwallows(keyData);
            }
            if (ShellKeys.IsPalette(k)) { OpenPalette(); return true; }
            if (!shellNew) return false;
            string place = ShellKeys.PlaceOf(k);
            if (place != null) { ShellGo(place); return true; }
            if (ShellKeys.IsFold(k)) { ShellToggleFold(); return true; }
            return false;
        }

        static bool PaletteSwallows(Keys keyData)
        {
            switch (keyData)
            {
                case Keys.F1:
                case Keys.F5:
                case Keys.Control | Keys.Enter:
                case Keys.Control | Keys.Shift | Keys.Enter:
                case Keys.Control | Keys.T:
                case Keys.Control | Keys.Oemcomma:
                case Keys.Control | Keys.F:
                case Keys.Control | Keys.Shift | Keys.C:
                case Keys.Alt | Keys.Left:
                case Keys.Alt | Keys.Right:
                case Keys.Alt | Keys.Home:
                    return true;
            }
            return false;
        }
    }
}
