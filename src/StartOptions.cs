namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;

    // What the window is started with: --demo, --theme, --layout, --fold, --shot, --size, --page and --select.
    // Command line options (such as /test) are not here: StartOptions.IsGui says which way a start goes.
    public sealed class StartOptions
    {
        public const string ApplyUpdate = "--apply-update";

        public bool Demo;
        public bool Fold;
        // The name of a theme, as Palettes.Choices spells it, or null.
        public string Theme;
        // "new", "classic" or null.
        public string Layout;
        // The file of --shot, or null.
        public string Shot;
        // 0 when --size was not given.
        public int Width, Height;
        // A page of --page, in lower case, or null.
        public string Page;
        public string Select;
        // The state of the version card in a picture (VersionHost.ShotStates), or null.
        public string UpdateState;
        // The options that were not understood, as written, such as "--x".
        public readonly List<string> Ignored = new List<string>();
        // What the window says in its status bar about them.
        public readonly List<string> Notes = new List<string>();

        public static readonly string[] Pages = { "welcome", "compose", "devices", "sent", "activity", "settings", "about", "shortcuts", "commandline", "whatsnew", "palette", "home" };

        static readonly string[] WithValue = { "--theme", "--layout", "--shot", "--size", "--page", "--select", VersionHost.StateArg };
        static readonly string[] Flags = { "--demo", "--fold" };

        public bool HasSize
        {
            get { return Width > 0 && Height > 0; }
        }

        // The note for the status bar, or "".
        public string Note
        {
            get { return string.Join(" ", Notes.ToArray()); }
        }

        public static bool IsApplyUpdate(string[] args)
        {
            return args != null && args.Length > 0 && string.Equals(args[0], ApplyUpdate, StringComparison.OrdinalIgnoreCase);
        }

        // "--demo", "/demo" or "--theme=dark" to "--demo" or "--theme". Null when the argument is not an option.
        static string Key(string arg, out string inline)
        {
            inline = null;
            if (string.IsNullOrEmpty(arg)) return null;
            string a = arg;
            if (a.StartsWith("/", StringComparison.Ordinal) && a.Length > 1) a = "--" + a.Substring(1);
            else if (a.StartsWith("--", StringComparison.Ordinal)) { if (a.Length < 3) return null; }
            else if (a.StartsWith("-", StringComparison.Ordinal) && a.Length > 1) a = "-" + a;
            else return null;
            int eq = a.IndexOf('=');
            if (eq > 2)
            {
                inline = a.Substring(eq + 1);
                a = a.Substring(0, eq);
            }
            return a.ToLowerInvariant();
        }

        static bool Known(string key, string[] list)
        {
            return Array.IndexOf(list, key) >= 0;
        }

        // The options of the command line (/test, /script, and so on), which start no window.
        static bool IsCliOption(string key)
        {
            switch (key.Substring(2))
            {
                case "script":
                case "title":
                case "body":
                case "sender":
                case "severity":
                case "window":
                case "style":
                case "permissions":
                case "test":
                case "brand":
                case "?":
                case "h":
                case "help":
                    return true;
            }
            return false;
        }

        // True when NotifyVice opens its window: no arguments, or only the options of the window. An option that is not
        // known is left out of the count, but needs at least one option of the window next to it: "--x" alone is an error.
        public static bool IsGui(string[] args)
        {
            if (args == null || args.Length == 0) return true;
            if (IsApplyUpdate(args)) return false;
            bool any = false;
            for (int i = 0; i < args.Length; i++)
            {
                string inline;
                string key = Key(args[i], out inline);
                if (key == null) continue;
                if (key == ApplyUpdate) return false;
                if (Known(key, Flags)) { any = true; continue; }
                if (Known(key, WithValue))
                {
                    any = true;
                    if (inline == null && i + 1 < args.Length) i++;
                    continue;
                }
                if (IsCliOption(key)) return false;
            }
            return any;
        }

        // Reads the options of the window. What is not understood is listed in Ignored and Notes and changes nothing.
        public static StartOptions Parse(string[] args)
        {
            StartOptions o = new StartOptions();
            if (args == null) return o;
            for (int i = 0; i < args.Length; i++)
            {
                string inline;
                string key = Key(args[i], out inline);
                if (key == null) continue;
                if (key == "--demo") { o.Demo = true; continue; }
                if (key == "--fold") { o.Fold = true; continue; }
                if (!Known(key, WithValue))
                {
                    o.Ignore(key, null);
                    continue;
                }
                string value = inline;
                if (value == null)
                {
                    if (i + 1 < args.Length) value = args[++i];
                }
                if (string.IsNullOrEmpty(value))
                {
                    o.Ignore(key, "it needs a value");
                    continue;
                }
                o.Set(key, value);
            }
            return o;
        }

        void Ignore(string key, string why)
        {
            Ignored.Add(key);
            Notes.Add("NotifyVice ignored " + key + (why != null ? " (" + why + ")" : "") + ".");
        }

        void Set(string key, string value)
        {
            switch (key)
            {
                case "--theme":
                    string name = ThemeName(value);
                    if (name == null) Ignore(key, "use " + string.Join(", ", Palettes.Choices));
                    else Theme = name;
                    break;
                case "--layout":
                    string l = value.Trim().ToLowerInvariant();
                    if (l == "new" || l == "classic") Layout = l;
                    else Ignore(key, "use new or classic");
                    break;
                case "--shot":
                    Shot = value;
                    break;
                case "--size":
                    int w, h;
                    if (ParseSize(value, out w, out h)) { Width = w; Height = h; }
                    else Ignore(key, "use WxH, such as 1280x840");
                    break;
                case "--page":
                    string p = value.Trim().ToLowerInvariant();
                    if (Array.IndexOf(Pages, p) >= 0) Page = p;
                    else Ignore(key, "use " + string.Join(", ", Pages));
                    break;
                case "--select":
                    Select = value;
                    break;
                case VersionHost.StateArg:
                    string us = value.Trim().ToLowerInvariant();
                    if (Array.IndexOf(VersionHost.ShotStates, us) >= 0) UpdateState = us;
                    else Ignore(key, "use " + string.Join(", ", VersionHost.ShotStates));
                    break;
            }
        }

        // The name as Palettes.Choices spells it, or null.
        public static string ThemeName(string value)
        {
            string v = (value ?? "").Trim();
            foreach (string c in Palettes.Choices) if (string.Equals(c, v, StringComparison.OrdinalIgnoreCase)) return c;
            return null;
        }

        // "1280x840" (also with X or the multiplication sign) within what a window can be.
        public static bool ParseSize(string text, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (string.IsNullOrEmpty(text)) return false;
            string[] p = text.Trim().ToLowerInvariant().Replace('×', 'x').Split('x');
            if (p.Length != 2) return false;
            int w, h;
            if (!int.TryParse(p[0], NumberStyles.None, CultureInfo.InvariantCulture, out w) || !int.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out h)) return false;
            if (w < 640 || w > 7680 || h < 400 || h > 4320) return false;
            width = w;
            height = h;
            return true;
        }
    }
}
