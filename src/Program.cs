namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Runtime.InteropServices;
    using System.Windows.Forms;

    public static class Program
    {
        public const string Developer = AppInfo.Developer;
        public const string BuildDate = AppInfo.BuildDate;

        [DllImport("kernel32.dll")]
        static extern bool AttachConsole(int pid);

        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        public static string Location
        {
            get { return AppInfo.Location; }
        }

        public static bool IsAdmin
        {
            get
            {
                try
                {
                    return new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent()).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
                }
                catch (Exception) { return false; }
            }
        }

        static Icon icon;

        public static Icon AppIcon()
        {
            if (icon != null) return icon;
            try
            {
                using (System.IO.Stream s = typeof(Program).Assembly.GetManifestResourceStream("NotifyVice.ico"))
                {
                    if (s != null) icon = new Icon(s);
                }
            }
            catch (Exception) { }
            return icon;
        }

        public static string OsVersion()
        {
            return AppInfo.OsVersion();
        }

        // What the window was started with. Set before the window is made.
        public static StartOptions Start = new StartOptions();

        // The exit code of a window run. A --shot run that cannot save its picture sets 1.
        public static int ExitCode;

        static void Crashed(Exception ex)
        {
            if (ex == null) return;
            try { ProblemLog.Add(DateTime.Now, ex.Message); } catch (Exception) { }
            try { Telemetry.Crash(ex); } catch (Exception) { }
        }

        [STAThread]
        public static int Main(string[] args)
        {
            if (args == null) args = new string[0];
            if (StartOptions.IsApplyUpdate(args)) return UpdatesUi.Apply(args);
            if (!StartOptions.IsGui(args))
            {
                try { AttachConsole(-1); } catch (Exception) { }
                Console.WriteLine();
                return Cli.Run(args);
            }
            Start = StartOptions.Parse(args);
            ShellHostStart.Cli = Start.Layout;
            ShellHostStart.Fold = Start.Fold;
            ShellHostStart.Shot = Start.Shot != null;
            if (Start.Shot != null)
            {
                // A picture changes nothing: no settings are written, nothing is checked or counted.
                Prefs.ReadOnly = true;
                UpdatesUi.Screenshot = true;
                Telemetry.Screenshot = true;
            }
            AppDomain.CurrentDomain.UnhandledException += delegate (object sender, UnhandledExceptionEventArgs e)
            {
                Exception ex = e.ExceptionObject as Exception;
                Crashed(ex);
                try { Console.Error.WriteLine(ex != null ? ex.ToString() : "Unknown error"); } catch (Exception) { }
                MessageBox.Show(ex != null ? ex.ToString() : "Unknown error", "NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            try { SetProcessDPIAware(); } catch (Exception) { }
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
            }
            catch (InvalidOperationException) { }
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) Dpi.Scale = Math.Max(1f, g.DpiX / 96f);
            }
            catch (Exception) { }
            Fonts.Init();
            try { Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException); } catch (Exception) { }
            Application.ThreadException += delegate (object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                if (Safe.Reporter != null) Safe.Report(e.Exception);
                else
                {
                    Crashed(e.Exception);
                    MessageBox.Show(e.Exception.Message, "NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            using (MainForm f = new MainForm(Start.Demo))
            {
                Application.Run(f);
            }
            return ExitCode;
        }
    }
}
