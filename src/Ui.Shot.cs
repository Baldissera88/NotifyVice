namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Drawing.Imaging;
    using System.Windows.Forms;

    // --shot <file.png>, used with --demo: opens the page that --page names, waits for the demo reads, saves a picture of
    // the window (or of the dialog the page opens) and exits. Nothing is saved in this run: Prefs.ReadOnly is set.
    public sealed partial class MainForm
    {
        System.Windows.Forms.Timer shotTimer;
        bool shotStarted;
        int shotPhase, shotTicks;

        void ShotBegin()
        {
            if (shotStarted) return;
            shotStarted = true;
            StartOptions o = Program.Start;
            if (o.HasSize) ClientSize = new Size(o.Width, o.Height);
            ShotSample();
            // Keep the pointer out of the picture, so nothing shows as hovered.
            try { Cursor.Position = new Point(Screen.PrimaryScreen.Bounds.Right - 2, Screen.PrimaryScreen.Bounds.Bottom - 2); } catch (Exception) { }
            shotTimer = new System.Windows.Forms.Timer();
            shotTimer.Interval = 250;
            shotTimer.Tick += delegate { ShotTick(); };
            shotTimer.Start();
        }

        // A sample message on Compose, so the preview shows something.
        void ShotSample()
        {
            if (tTitle.Text.Trim().Length > 0) return;
            tTitle.Text = "Planned restart tonight at 22:00";
            tBody.Text = "Windows updates are installed tonight.\r\nSave your work and leave the PC on. It restarts by itself at 22:00.";
            sSeverity.Selected = (int)Severity.Warning;
            ComposeChanged();
        }

        void ShotTick()
        {
            try
            {
                shotTicks++;
                // About 20 seconds at most for the demo reads. After that the picture is taken as it is.
                if (shotPhase == 0)
                {
                    if ((!busy && allDevices != null) || shotTicks > 80)
                    {
                        shotPhase = 1;
                        shotTicks = 0;
                        ShotOpenPage();
                    }
                    return;
                }
                if (shotPhase == 1)
                {
                    bool dialog = ShotDialog() != null;
                    bool reading = busy || (Program.Start.Page == "sent" && messages.Current != null && !messages.Current.ReceiptsRead);
                    if (shotTicks < (dialog ? 6 : 4) || (reading && shotTicks < 60)) return;
                    shotPhase = 2;
                    ShotSave();
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Screenshot failed: " + ex.Message);
                ShotEnd(1);
            }
        }

        // The window of a dialog that the page opened, or null.
        static Form ShotDialogOf(Form main)
        {
            Form found = null;
            foreach (Form f in Application.OpenForms) if (f != main && f.Visible && !f.IsDisposed) found = f;
            return found;
        }

        Form ShotDialog()
        {
            return ShotDialogOf(this);
        }

        void ShotOpenPage()
        {
            StartOptions o = Program.Start;
            string page = o.Page ?? "compose";
            switch (page)
            {
                case "welcome": ShowWelcome(); break;
                case "compose": ShotPlace(ShellPlaces.Compose, TabCompose); break;
                case "devices":
                    ShotPlace(ShellPlaces.Devices, TabDevices);
                    if (o.Select != null)
                    {
                        foreach (Device d in devices.Rows)
                        {
                            if (!Has(d.Name, o.Select) && !Has(d.User, o.Select)) continue;
                            devices.Select(d);
                            break;
                        }
                    }
                    break;
                case "sent":
                    ShotPlace(ShellPlaces.Sent, TabSent);
                    ShotPickSent(o.Select);
                    break;
                case "activity": ShotPlace(ShellPlaces.Activity, TabActivity); break;
                case "home":
                    if (!shellNew) SwitchLayout(LayoutChoice.New);
                    ShellGo(ShellPlaces.Home);
                    break;
                case "palette": OpenPaletteWith(o.Select ?? ""); break;
                case "settings":
                    string id = o.Select;
                    BeginInvoke((MethodInvoker)delegate { RunSettings(this, id); });
                    break;
                case "about": BeginInvoke((MethodInvoker)delegate { About(); }); break;
                case "shortcuts": BeginInvoke((MethodInvoker)delegate { ShowShortcuts(); }); break;
                case "commandline": BeginInvoke((MethodInvoker)delegate { ShowCommandLine(); }); break;
                case "whatsnew": BeginInvoke((MethodInvoker)delegate { ShowWhatsNew(); }); break;
            }
        }

        void ShotPlace(string place, int tab)
        {
            if (shellNew) ShellGo(place);
            else tabs.Selected = tab;
        }

        // Selects the message of --select on Sent, or the first one, so the results show.
        void ShotPickSent(string text)
        {
            Sent pick = null;
            foreach (Sent s in messages.Rows)
            {
                if (pick == null) pick = s;
                if (text != null && Has(s.Title, text)) { pick = s; break; }
            }
            if (pick != null) messages.Select(pick);
            if (messages.Current != null && !messages.Current.ReceiptsRead) ReadResults(messages.Current, false);
        }

        void ShotSave()
        {
            Form target = ShotDialog() ?? this;
            string path = Program.Start.Shot;
            Rectangle b = target.Bounds;
            int code = 0;
            try
            {
                using (Bitmap bmp = new Bitmap(b.Width, b.Height))
                {
                    bool done = false;
                    // The picture of the screen shows what a user sees, also the menus and the shadows. The window can draw itself when it does not fit on the screen.
                    if (Screen.PrimaryScreen.Bounds.Contains(b))
                    {
                        try
                        {
                            using (Graphics g = Graphics.FromImage(bmp)) g.CopyFromScreen(b.Location, Point.Empty, b.Size);
                            done = true;
                        }
                        catch (Exception) { }
                    }
                    if (!done) target.DrawToBitmap(bmp, new Rectangle(0, 0, b.Width, b.Height));
                    bmp.Save(path, ImageFormat.Png);
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Screenshot failed: " + ex.Message);
                code = 1;
            }
            ShotEnd(code);
        }

        void ShotEnd(int code)
        {
            if (shotTimer != null) shotTimer.Stop();
            Program.ExitCode = code;
            List<Form> open = new List<Form>();
            foreach (Form f in Application.OpenForms) if (f != this) open.Add(f);
            foreach (Form f in open)
            {
                try { f.Close(); } catch (Exception) { }
            }
            BeginInvoke((MethodInvoker)delegate { Close(); });
            // A dialog that is still open must not keep the run alive: leave after a short while.
            System.Windows.Forms.Timer leave = new System.Windows.Forms.Timer();
            leave.Interval = 3000;
            leave.Tick += delegate { Environment.Exit(code); };
            leave.Start();
        }
    }
}
