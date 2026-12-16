namespace NotifyVice
{
    using System;
    using System.Globalization;
    using System.IO;
    using System.Text;

    public static class Cli
    {
        public static string Version
        {
            get { return AppInfo.Version; }
        }

        public static string UserName
        {
            get { return Environment.UserDomainName + "\\" + Environment.UserName; }
        }

        public static bool IsDemo(string a)
        {
            return string.Equals(a, "--demo", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "/demo", StringComparison.OrdinalIgnoreCase);
        }

        public static readonly string[][] Help =
        {
            new string[] { "NotifyVice.exe", "Open the window" },
            new string[] { "/test", "Show a sample message on this PC, as a device would. No tenant is needed" },
            new string[] { "/script <file>", "Write the script a device runs for a sample message, to review or test it" },
            new string[] { "  /title <text>", "Title of the sample message, with /test or /script" },
            new string[] { "  /body <text>", "Text of the sample message" },
            new string[] { "  /severity <level>", "information, warning or urgent" },
            new string[] { "  /window", "Show a window that must be confirmed, instead of a notification" },
            new string[] { "  /style <style>", "Colours of the window: system, light, dark or vice" },
            new string[] { "  /brand <name>", "Use a brand from the brand folder: sender, icon and banner" },
            new string[] { "/permissions", "List the Microsoft Graph permissions NotifyVice asks for" },
            new string[] { "--demo", "Open the window with a sample tenant" },
            new string[] { "--theme <name>", "Use this theme for this run only: Light, Dark, Vice, Terminal, Amber or Synthwave. System follows Windows" },
            new string[] { "--layout new|classic", "Use this layout for this run only. A policy that fixes the layout wins over it" },
            new string[] { "--fold", "With the new layout: start with the sidebar folded" },
            new string[] { "--shot <file.png>", "Save a picture of the window and exit. Nothing is saved in this run. Use it with --demo" },
            new string[] { "  --size <WxH>", "Size of the window for --shot, such as 1280x840" },
            new string[] { "  --page <name>", "The page for --shot: home, compose, devices, sent, activity, welcome, palette, settings, about, shortcuts, commandline or whatsnew" },
        };

        public static void Usage()
        {
            Console.WriteLine("NotifyVice " + Version + " - send messages to Windows devices in Intune");
            Console.WriteLine();
            foreach (string[] h in Help) Console.WriteLine("  " + h[0].PadRight(26) + h[1]);
            Console.WriteLine();
            Console.WriteLine("Exit codes: 0 done, 1 error");
        }

        public static int Run(string[] args)
        {
            string script = null;
            bool permissions = false, test = false;
            Message m = new Message();
            m.Title = "Test message from NotifyVice";
            m.Body = "This is a test. Nothing needs to be done.";
            m.Sender = "IT";
            try
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string a = args[i].TrimStart('/', '-').ToLowerInvariant();
                    switch (a)
                    {
                        case "script": script = Next(args, ref i); break;
                        case "title": m.Title = Next(args, ref i); break;
                        case "body": m.Body = Next(args, ref i); break;
                        case "sender": m.Sender = Next(args, ref i); break;
                        case "severity":
                            Severity s;
                            if (!Enum.TryParse(Next(args, ref i), true, out s)) throw new ArgumentException("Severity is information, warning or urgent.");
                            m.Severity = s;
                            break;
                        case "window": m.Display = Display.Window; break;
                        case "style":
                            m.Style = Next(args, ref i).ToLowerInvariant();
                            if (Array.IndexOf(new string[] { "system", "light", "dark", "vice" }, m.Style) < 0) throw new ArgumentException("Style is system, light, dark or vice.");
                            break;
                        case "permissions": permissions = true; break;
                        case "test": test = true; break;
                        case "brand":
                            string bn = Next(args, ref i);
                            Brand found = null;
                            foreach (Brand b in Brand.LoadAll(Brand.Root)) if (string.Equals(b.Name, bn, StringComparison.OrdinalIgnoreCase)) found = b;
                            if (found == null) throw new ArgumentException("No brand named " + bn + " in " + Brand.Root + ".");
                            m.BrandName = found.Name;
                            m.Icon = found.Icon;
                            m.Banner = found.Banner;
                            if (found.Sender.Length > 0) m.Sender = found.Sender;
                            break;
                        case "?":
                        case "h":
                        case "help": Usage(); return 0;
                        default: throw new ArgumentException("Unknown argument: " + args[i]);
                    }
                }
                if (permissions)
                {
                    Console.WriteLine("Delegated Microsoft Graph permissions:");
                    foreach (string p in GraphSession.Permissions) Console.WriteLine("  " + p);
                    return 0;
                }
                if (test)
                {
                    Receipt r = LocalTest.Run(m);
                    Console.WriteLine(r.Output.Length > 0 ? r.Output : r.ResultText);
                    return r.Result == ResultKind.Failed ? 1 : 0;
                }
                if (script != null)
                {
                    File.WriteAllText(script, DeviceScript.For(m), new UTF8Encoding(true));
                    Console.WriteLine("Wrote " + Path.GetFullPath(script) + ". Run it as a signed-in user: powershell.exe -ExecutionPolicy Bypass -File \"" + script + "\"");
                    return 0;
                }
                Usage();
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                return 1;
            }
        }

        static string Next(string[] args, ref int i)
        {
            if (i + 1 >= args.Length) throw new ArgumentException(args[i] + " needs a value.");
            return args[++i];
        }

        public static string Num(int n)
        {
            return n.ToString(CultureInfo.InvariantCulture);
        }
    }
}
