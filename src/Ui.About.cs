namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Drawing;
    using System.Text;
    using System.Windows.Forms;

    // About NotifyVice, Keyboard shortcuts and Command line: pages with cards, opened from the Help menu.
    public sealed class AboutDialog : PageForm
    {
        public const string AboutPart = "about", ShortcutsPart = "shortcuts", CommandLinePart = "commandline";
        readonly KeyTable cli;

        public static string TitleFor(string part)
        {
            return part == CommandLinePart ? "Command line" : part == ShortcutsPart ? "Keyboard shortcuts" : "About NotifyVice";
        }

        public AboutDialog(Theme t) : this(t, AboutPart)
        {
        }

        public AboutDialog(Theme t, string page) : base(TitleFor(page), t)
        {
            if (page == CommandLinePart)
            {
                Add(new SectionTitle("Command line"));
                cli = new KeyTable(true, HelpTexts.CommandLine);
                Add(cli);
                Add(new SettingRow(Glyphs.Info, "Options need no sign-in", "/test, /script and /permissions work without a tenant. Quote a value that has spaces.", null));
            }
            else if (page == ShortcutsPart)
            {
                Add(new SectionTitle("Keyboard shortcuts"));
                bool newLayout = AppHooks.CurrentLayout != null && string.Equals(AppHooks.CurrentLayout(), "new", StringComparison.OrdinalIgnoreCase);
                Add(new KeyTable(false, HelpTexts.ShortcutsFor(newLayout)));
            }
            else BuildAbout();
            if (page == ShortcutsPart) return;

            FlatButton bCopy = new FlatButton("Copy details", Glyphs.Copy);
            bCopy.Dock = DockStyle.Left;
            bCopy.ApplyTheme(t);
            bCopy.Click += Safe.Wrap(delegate
            {
                StringBuilder b = new StringBuilder();
                b.Append("NotifyVice ").Append(AppInfo.Version).Append(" (built ").Append(AppInfo.BuildDate).Append(") by ").Append(AppInfo.Developer).Append("\r\n");
                b.Append("Windows: ").Append(AppInfo.OsVersion()).Append("\r\n");
                b.Append(".NET: ").Append(Environment.Version).Append(Environment.Is64BitProcess ? ", 64-bit" : ", 32-bit").Append("\r\n");
                b.Append("User: ").Append(Cli.UserName).Append("\r\n");
                b.Append("Program: ").Append(AppInfo.Location).Append("\r\n");
                b.Append("Settings: ").Append(Prefs.Location).Append("\r\n");
                if (cli != null) b.Append("\r\n").Append(cli.AsText());
                bCopy.Text = Menus.Copy(b.ToString()) ? "Copied" : "Clipboard busy";
            });
            footer.Controls.Add(bCopy);
        }

        void BuildAbout()
        {
            AboutHero hero = new AboutHero();
            hero.Version = "Version " + AppInfo.Version;
            hero.Detail = "Built " + AppInfo.BuildDate;
            hero.Developer = AppInfo.Developer;
            hero.Blurb = HelpTexts.Blurb;
            hero.License = "Free to use under the Vice Tools License.  ·  A companion to LogVice, PolicyVice and TrackVice";
            Add(hero);

            Add(new SectionTitle("How it works"));
            Add(new SettingRow(Glyphs.Shield, "A remediation per message",
                "Each message is a remediation in Intune that runs as the signed-in user. Its detection script shows the message once per user and writes one line with the result, which NotifyVice reads back. " +
                "Send now runs it on each device like Run remediation. Send at next check-in assigns it to run once.", null));
            Add(new SectionTitle("Privacy"));
            Add(new SettingRow(Glyphs3.Lock, "What leaves this PC", HelpTexts.Privacy, null));
            Add(new SectionTitle("Permissions"));
            Add(new SettingRow(Glyphs3.Lock, "Microsoft Graph", "Delegated permissions: " + string.Join(", ", GraphSession.Permissions) + ". An Intune role that can create and assign remediations and run them on devices.", null));
            Add(new SectionTitle("Licences"));
            Add(new SettingRow(Glyphs3.Warning, "On the devices", "Remediations need Windows Enterprise or Education E3 or E5, Microsoft 365 F3, or Windows 365 Enterprise on the devices. Messages reach only Windows devices that Intune manages.", null));

            Add(new SectionTitle("Updates and source"));
            if (AppHooks.UpdateStatus != null || AppHooks.CheckNow != null)
            {
                SettingRow rowUpdate = new SettingRow(Glyphs2.Sync, "Updates", AppHooks.UpdateStatus != null ? AppHooks.UpdateStatus() : "Releases are published on GitHub.", AppHooks.CheckNow != null ? new ButtonStrip(SmallButton("Check now", delegate { AppHooks.CheckNow(this); })) : null);
                Add(rowUpdate);
            }
            if (AppHooks.WhatsNew != null) Add(new SettingRow(Glyphs3.Message, "What's new", "Read what changed in this version and the ones before it.", new ButtonStrip(SmallButton("Show", delegate { AppHooks.WhatsNew(this); }))));
            Add(new SettingRow(Glyphs3.Link, "NotifyVice on GitHub", "The releases, the source and the issues. " + AppInfo.RepoUrl, new ButtonStrip(SmallButton("Open", delegate { MainForm.OpenUrl(AppInfo.RepoUrl); }))));
        }
    }
}
