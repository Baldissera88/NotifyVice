namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Windows.Forms;

    // The Help menu and the pages it opens.
    public sealed partial class MainForm
    {
        partial void OpenHelpMenu(Control anchor)
        {
            ContextMenuStrip m = Menus.New(theme);
            Menus.Add(m, "Welcome", delegate { ShowWelcome(); });
            Menus.Add(m, "What's new", delegate { ShowWhatsNew(); });
            Menus.Add(m, "Keyboard shortcuts", delegate { ShowShortcuts(); });
            Menus.Add(m, "Command line", delegate { ShowCommandLine(); });
            Menus.Separator(m);
            Menus.Add(m, "Report a problem…", delegate { OpenProblem(); });
            Menus.Add(m, "Suggest a feature…", delegate { OpenFeature(); });
            Menus.Separator(m);
            Menus.Add(m, "NotifyVice on GitHub", delegate { OpenUrl(AppInfo.RepoUrl); });
            Menus.Separator(m);
            if (AppHooks.CurrentLayout != null && AppHooks.SetLayout != null)
            {
                bool isNew = string.Equals(AppHooks.CurrentLayout(), "new", StringComparison.OrdinalIgnoreCase);
                Menus.Add(m, isNew ? "Classic layout" : "Try the new layout", delegate { SwitchLayout(isNew ? "classic" : "new"); });
                Menus.Separator(m);
            }
            Menus.Add(m, "About NotifyVice", delegate { About(); });
            m.Show(anchor, new Point(0, anchor.Height));
        }

        partial void ShowShortcuts()
        {
            using (AboutDialog d = new AboutDialog(theme, AboutDialog.ShortcutsPart)) d.ShowDialog(this);
        }

        partial void ShowCommandLine()
        {
            using (AboutDialog d = new AboutDialog(theme, AboutDialog.CommandLinePart)) d.ShowDialog(this);
        }

        partial void OpenProblem()
        {
            using (ProblemDialog d = new ProblemDialog(theme, MakeProblem())) d.ShowDialog(this);
        }

        partial void OpenFeature()
        {
            using (FeatureDialog d = new FeatureDialog(theme)) d.ShowDialog(this);
        }

        // Everything that could name a tenant, a user, a device, a group or a brand is taken out of what NotifyVice adds to a report.
        // The names seen earlier in this run count too, also those of a tenant that was signed out since.
        ProblemReport MakeProblem()
        {
            ScrubNames.Add(Environment.MachineName);
            ScrubNames.Add(Environment.UserName);
            ScrubNames.Add(Environment.UserDomainName);
            foreach (Tenant t in tenants) ScrubNames.AddTenant(t);
            foreach (ITenantApi api in sessions.Values) ScrubNames.AddApi(api);
            ScrubNames.AddDevices(allDevices);
            ScrubNames.AddGroups(targetGroups);
            try
            {
                foreach (Brand b in Brand.LoadAll(Brand.Root))
                {
                    ScrubNames.Add(b.Name);
                    ScrubNames.Add(b.Sender);
                }
            }
            catch (Exception) { }
            ScrubNames.AddSent(sent);
            List<string> names = ScrubNames.All();
            return ProblemReport.Make(AppInfo.Version, AppInfo.OsVersion(), Feedback.ModeName(demo, tenant != null), ProblemLog.Recent(), names);
        }
    }
}
