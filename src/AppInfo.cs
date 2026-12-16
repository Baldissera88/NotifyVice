namespace NotifyVice
{
    using System;
    using System.IO;

    // What NotifyVice is: its name, version and where it lives. No Windows Forms, so tests can use it.
    public static class AppInfo
    {
        public const string Name = "NotifyVice";
        public const string Repo = "Baldissera88/NotifyVice";
        public const string RepoUrl = "https://github.com/Baldissera88/NotifyVice";
        public const string Developer = "Daniel L. Baldissera";
        public const string BuildDate = "16 December 2026";

        public static string Version
        {
            get
            {
                object[] a = typeof(AppInfo).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false);
                return a.Length > 0 ? ((System.Reflection.AssemblyInformationalVersionAttribute)a[0]).InformationalVersion : typeof(AppInfo).Assembly.GetName().Version.ToString();
            }
        }

        // The full path of the running program.
        public static string Location
        {
            get
            {
                try
                {
                    string p = typeof(AppInfo).Assembly.Location;
                    if (!string.IsNullOrEmpty(p)) return p;
                }
                catch (Exception) { }
                try { return Path.GetFullPath(Environment.GetCommandLineArgs()[0]); }
                catch (Exception) { return ""; }
            }
        }

        public static string OsVersion()
        {
            try
            {
                using (Microsoft.Win32.RegistryKey hklm = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, Microsoft.Win32.RegistryView.Registry64))
                using (Microsoft.Win32.RegistryKey k = hklm.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (k != null)
                    {
                        string name = Convert.ToString(k.GetValue("ProductName"));
                        string disp = Convert.ToString(k.GetValue("DisplayVersion"));
                        string build = Convert.ToString(k.GetValue("CurrentBuild"));
                        int b;
                        if (int.TryParse(build, out b) && b >= 22000) name = name.Replace("Windows 10", "Windows 11");
                        return (name + " " + disp).Trim() + " (" + build + ")";
                    }
                }
            }
            catch (Exception) { }
            return Environment.OSVersion.VersionString;
        }
    }
}
