namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.IO;
    using System.Net;
    using System.Text;
    using System.Windows.Forms;

    // The usage data of this run: starts it, counts, sends the days that wait 20 seconds after the start, and writes at exit.
    // Only the NotifyVice window does this. The command line never counts and never sends.
    public static class Telemetry
    {
        // The Application Insights connection string of this build. It can only send data, not read it. Empty: the feature does not exist in this build.
        // The same Application Insights resource as LogVice: one workbook shows all the Vice tools side by side.
        public const string ConnectionString = "InstrumentationKey=79bde6ec-049e-459f-9f16-d927278deb8e;IngestionEndpoint=https://northeurope-2.in.applicationinsights.azure.com/;LiveEndpoint=https://northeurope.livediagnostics.monitor.azure.com/;ApplicationId=3fe6b4a6-4d56-4f7b-b8e4-a7082e3e8829";
        const string DemoString = "InstrumentationKey=00000000-0000-0000-0000-000000000000;IngestionEndpoint=https://example.invalid/";

        // Screenshots of the usage pages pretend that the build has a connection string.
        public static bool ShotDemo;
        // True in a screenshot run (--shot): nothing is counted or sent. Set before the window starts.
        public static bool Screenshot;

        // Says why nothing may be sent now, or null. The default looks at this device.
        public static Func<string> Gate = DeviceBlock;

        static UsageData data;
        static bool started, suppressed;
        static System.Threading.Timer sendTimer;
        static readonly object sync = new object();

        public static ConnectionInfo Info
        {
            get { return ConnectionInfo.Parse(ConnectionString) ?? (ShotDemo ? ConnectionInfo.Parse(DemoString) : null); }
        }

        public static UsageData Data
        {
            get
            {
                lock (sync)
                {
                    if (data == null)
                    {
                        data = new UsageData(new PrefsSettingStore(), NotifyPolicy.Live, Info, null);
                        data.Env = ReadEnvironment;
                        data.Post = HttpPost;
                    }
                    return data;
                }
            }
        }

        static UsageEnvironment ReadEnvironment()
        {
            string install = "exe";
            try
            {
                string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                if (pf.Length > 0 && AppInfo.Location.StartsWith(pf, StringComparison.OrdinalIgnoreCase)) install = "msi";
            }
            catch (Exception) { }
            return UsageEnvironment.Read(new LiveRegistry(), Theme.SavedName(), install);
        }

        // Why this device may not send: SYSTEM, Windows PE, Windows setup or the ESP, a task sequence. Null when it may.
        static string DeviceBlock()
        {
            try
            {
                using (System.Security.Principal.WindowsIdentity id = System.Security.Principal.WindowsIdentity.GetCurrent())
                    if (id.IsSystem) return "NotifyVice runs as SYSTEM.";
            }
            catch (Exception) { }
            IRegSource reg = new LiveRegistry();
            foreach (string k in reg.SubKeys(@"HKLM\SYSTEM\CurrentControlSet\Control"))
                if (string.Equals(k, "MiniNT", StringComparison.OrdinalIgnoreCase)) return "NotifyVice runs in Windows PE.";
            string oobe = reg.Value(@"HKLM\SYSTEM\Setup", "OOBEInProgress");
            string setup = reg.Value(@"HKLM\SYSTEM\Setup", "SystemSetupInProgress");
            if (oobe == "1" || setup == "1" || Environment.UserName.StartsWith("defaultuser", StringComparison.OrdinalIgnoreCase)) return "Windows setup is running.";
            try
            {
                foreach (string n in new string[] { "TSManager", "TsProgressUI" })
                {
                    System.Diagnostics.Process[] ps = System.Diagnostics.Process.GetProcessesByName(n);
                    bool any = ps.Length > 0;
                    foreach (System.Diagnostics.Process p in ps) p.Dispose();
                    if (any) return "A task sequence is running.";
                }
            }
            catch (Exception) { }
            return null;
        }

        public static string Blocked
        {
            get
            {
                try
                {
                    Func<string> g = Gate;
                    return g == null ? null : g();
                }
                catch (Exception) { return "The device could not be checked."; }
            }
        }

        // Usage data is on: the build has it, the policy does not turn it off and the person said yes.
        public static bool On
        {
            get
            {
                try { return Data.IsOn; }
                catch (Exception) { return false; }
            }
        }

        // The policy DisableUsageData is set: the question and the switch are hidden or locked.
        public static bool PolicyOff
        {
            get
            {
                try { return Data.PolicyOff; }
                catch (Exception) { return false; }
            }
        }

        // False when this build has no usage data, or the policy turns it off. The Settings row is hidden.
        public static bool Available
        {
            get
            {
                try { return Data.Available && !Data.PolicyOff; }
                catch (Exception) { return false; }
            }
        }

        // Turns usage data on or off. Off removes the install ID and every count.
        public static void SetOn(bool on)
        {
            try
            {
                Data.SetOn(on);
                if (on && started && !suppressed && Data.IsOn) Data.Load();
            }
            catch (Exception) { }
        }

        // Records that the question was shown, on the Start page or in the window, so it is asked once in total.
        public static void MarkAsked()
        {
            try { Data.MarkAsked(); }
            catch (Exception) { }
        }

        // Opens the What is sent window.
        public static void ShowWhatIsSent(IWin32Window owner)
        {
            using (UsageForm f = new UsageForm(Theme.Named(Theme.SavedName()), Data, ShotDemo ? UsageData.SampleId : null)) f.ShowDialog(owner);
        }

        public static void Count(string name)
        {
            try
            {
                if (started && !suppressed) Data.Count(name);
            }
            catch (Exception) { }
        }

        // Not in a screenshot run, and not where the gate says no: SYSTEM, Windows PE, setup, a task sequence.
        public static void Start(bool screenshot)
        {
            try
            {
                if (screenshot || Screenshot || !Data.Available) return;
                if (Blocked != null) { suppressed = true; return; }
                started = true;
                if (!Data.IsOn) return;
                Data.Load();
                Data.Count("starts");
                sendTimer = new System.Threading.Timer(delegate
                {
                    try
                    {
                        if (Blocked != null) return;
                        Data.SendPending(DateTime.UtcNow);
                    }
                    catch (Exception) { }
                }, null, 20000, System.Threading.Timeout.Infinite);
            }
            catch (Exception) { }
        }

        public static void Exit()
        {
            try
            {
                if (sendTimer != null) { sendTimer.Dispose(); sendTimer = null; }
                if (started && !suppressed) Data.Flush();
            }
            catch (Exception) { }
        }

        public static void Crash(Exception ex)
        {
            try
            {
                if (started && !suppressed) Data.RecordCrash(ex);
            }
            catch (Exception) { }
        }

        // The window asks once, when the build has usage data, nobody has decided and this device may send.
        public static bool CanAsk
        {
            get
            {
                try { return (ShotDemo || (started && !suppressed)) && Data.NeedsQuestion; }
                catch (Exception) { return false; }
            }
        }

        // Asks the question in a window, once, when it can be asked, and keeps the answer. Closing the window is No thanks.
        // Returns true when the question was shown.
        public static bool AskOnce(IWin32Window owner, Theme t)
        {
            if (!CanAsk) return false;
            MarkAsked();
            using (UsageAskForm f = new UsageAskForm(t))
            {
                f.ShowDialog(owner);
                SetOn(f.TurnOn);
            }
            return true;
        }

        static bool HttpPost(string url, string body)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "POST";
                req.ContentType = "application/json; charset=utf-8";
                req.UserAgent = "NotifyVice/" + AppInfo.Version;
                req.Timeout = 10000;
                req.ReadWriteTimeout = 10000;
                req.AllowAutoRedirect = false;
                IWebProxy proxy = WebRequest.GetSystemWebProxy();
                if (proxy != null) proxy.Credentials = CredentialCache.DefaultNetworkCredentials;
                req.Proxy = proxy;
                byte[] bytes = new UTF8Encoding(false).GetBytes(body);
                req.ContentLength = bytes.Length;
                using (Stream s = req.GetRequestStream()) s.Write(bytes, 0, bytes.Length);
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    int code = (int)resp.StatusCode;
                    return code == 200 || code == 206;
                }
            }
            catch (WebException ex)
            {
                // Data the service refuses would be refused again: drop it.
                HttpWebResponse hr = ex.Response as HttpWebResponse;
                return hr != null && hr.StatusCode == HttpStatusCode.BadRequest;
            }
            catch (Exception) { return false; }
        }
    }

    public sealed partial class MainForm
    {
        partial void Count(string usageCounter)
        {
            Telemetry.Count(usageCounter);
        }

        // Starts the usage data of this run and writes it when the window closes. Set Telemetry.Screenshot first in a screenshot run.
        partial void InitUsage()
        {
            Telemetry.Start(false);
            FormClosed += delegate { Telemetry.Exit(); };
        }
    }

    // A page of this package with extra buttons in the footer.
    public abstract class UsagePageForm : PageForm
    {
        protected UsagePageForm(string title, Theme t) : base(title, t) { }

        // Adds a button to the left of the ones already in the footer.
        protected FlatButton AddFooterButton(string text, bool primary, EventHandler click)
        {
            FlatButton b = new FlatButton(text, null);
            b.Primary = primary;
            b.Dock = DockStyle.Right;
            b.Width = Math.Max(b.Width, Dpi.S(96));
            b.ApplyTheme(theme);
            b.Click += Safe.Wrap(click);
            Panel gap = new Panel();
            gap.Dock = DockStyle.Right;
            gap.Width = Dpi.S(8);
            footer.Controls.Add(gap);
            footer.Controls.Add(b);
            footer.Controls.SetChildIndex(b, 0);
            footer.Controls.SetChildIndex(gap, 1);
            return b;
        }
    }

    // The question, asked once: send anonymous usage data, or not. Closing the window is No thanks.
    public sealed class UsageAskForm : UsagePageForm
    {
        public bool TurnOn;

        public UsageAskForm(Theme t) : base(UsageText.Title, t)
        {
            Size = new Size(Dpi.S(760), Dpi.S(500));
            Add(new SectionTitle("Send anonymous usage data?"));
            Add(new SettingRow(Glyphs.Info, "Why NotifyVice asks", UsageText.Why, null));
            Add(new SettingRow(Glyphs.Shield, "What is sent, and what never is", UsageText.What, null));
            Add(new SettingRow(Glyphs2.Settings, "Off until you say yes", "This question comes once. " + UsageText.Off, null));
            bClose.Text = "No thanks";
            bClose.Primary = false;
            bClose.ApplyTheme(t);
            AddFooterButton("Turn on", true, delegate { TurnOn = true; DialogResult = DialogResult.OK; Close(); });
            AddFooterButton("What is sent", false, delegate { using (UsageForm f = new UsageForm(theme, Telemetry.Data, Telemetry.ShotDemo ? UsageData.SampleId : null)) f.ShowDialog(this); });
        }
    }

    // What is sent: the exact text of the next message, and the install ID.
    public sealed class UsageForm : UsagePageForm
    {
        readonly string json;
        FlatButton copyButton;

        public UsageForm(Theme t, UsageData data, string sampleId) : base("What usage data holds", t)
        {
            Size = new Size(Dpi.S(1000), Dpi.S(760));
            string id;
            bool today;
            json = data.Preview(DateTime.UtcNow, out id, out today);
            if (sampleId != null) id = sampleId;
            bool on = data.IsOn || sampleId != null;
            Add(new SectionTitle("What is sent"));
            Add(new SettingRow(Glyphs.Info, "Why NotifyVice asks", UsageText.Why, null));
            SettingRow idRow = new SettingRow(Glyphs.Shield, "Your anonymous install ID", on
                ? "A random number made when you turned usage data on. It is not made from anything on this PC, and it is deleted when you turn usage data off."
                : "Usage data is off, so there is no ID. A random one is made when you turn it on. The text below uses an empty one as an example.", null);
            idRow.Value = on ? id : "none";
            Add(idRow);
            Add(new SectionTitle(today ? "The message for today, as it would be sent tomorrow" : "The next message, exactly as it is sent"));
            SettingRow msg = new SettingRow(Glyphs.Log, "The message", json, null);
            msg.MonoDesc = true;
            Add(msg);
            Add(new SectionTitle("Details"));
            Add(new SettingRow(Glyphs.Shield, "What is sent, and what never is", UsageText.What + " " + UsageText.Where, null));
            Add(new SettingRow(Glyphs2.Code, "To the author of NotifyVice, over HTTPS", on
                ? "Sent once a day, 20 seconds after NotifyVice starts, for each earlier day that has not been sent. A crash is sent at the next start. If sending fails, NotifyVice tries again at the next start and drops days older than " + UsageData.KeepDays + " days. The address of your PC is not stored: every message says so to the service that receives it."
                : "Nothing is sent while usage data is off. The counts above are empty because nothing is counted.", null));
            copyButton = AddFooterButton("Copy the text", false, delegate { copyButton.Text = Menus.Copy(json) ? "Copied" : "Clipboard busy"; });
        }
    }

    // The question as a card on the Welcome page: send anonymous usage data, or not. Asked once. The card answers by itself
    // (Turn on, No thanks, What is sent) and then raises Answered, so the page can take it away.
    public sealed class UsagePrompt : FlatControl, IMeasured
    {
        readonly FlatButton bOn = new FlatButton("Turn on", null);
        readonly FlatButton bNo = new FlatButton("No thanks", null);
        readonly FlatButton bWhat = new FlatButton("What is sent", null);
        public event EventHandler Answered;

        public UsagePrompt()
        {
            TabStop = false;
            SetStyle(ControlStyles.Selectable, false);
            bOn.Primary = true;
            bOn.Click += Safe.Wrap(delegate { Telemetry.SetOn(true); Done(); });
            bNo.Click += Safe.Wrap(delegate { Telemetry.SetOn(false); Done(); });
            bWhat.Click += Safe.Wrap(delegate { Telemetry.ShowWhatIsSent(FindForm()); });
            Controls.Add(bOn);
            Controls.Add(bNo);
            Controls.Add(bWhat);
        }

        // True when the card should be shown: it can be asked and nobody has decided.
        public static bool Needed
        {
            get { return Telemetry.CanAsk; }
        }

        void Done()
        {
            if (Answered != null) Answered(this, EventArgs.Empty);
        }

        public IEnumerable<Control> Buttons
        {
            get { return new Control[] { bOn, bNo, bWhat }; }
        }

        int TextX
        {
            get { return Dpi.S(64); }
        }

        int TextW(int width)
        {
            return Math.Max(Dpi.S(80), width - TextX - Dpi.S(20));
        }

        int TextH(int width)
        {
            return Draw.WrapHeight(UsageText.Question, Fonts.Ui, TextW(width));
        }

        public int Measure(int width)
        {
            return Dpi.S(18) + Fonts.UiSemibold.Height + Dpi.S(6) + TextH(width) + Dpi.S(14) + bOn.Height + Dpi.S(18);
        }

        public override void ApplyTheme(Theme t)
        {
            base.ApplyTheme(t);
            bOn.ApplyTheme(t);
            bNo.ApplyTheme(t);
            bWhat.ApplyTheme(t);
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int y = Height - Dpi.S(18) - bOn.Height;
            bOn.Location = new Point(TextX, y);
            bNo.Location = new Point(bOn.Right + Dpi.S(8), y);
            bWhat.Location = new Point(bNo.Right + Dpi.S(8), y);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(T.Bg);
            Draw.Card(g, ClientRectangle, T);
            int s = Dpi.S(26);
            Draw.Glyph(g, Glyphs.Shield, new Rectangle(Dpi.S(20), Dpi.S(18), s, s), T.Accent);
            int tw = TextW(Width);
            int y = Dpi.S(18);
            Draw.Text(g, UsageText.Title, Fonts.UiSemibold, new Rectangle(TextX, y, tw, Fonts.UiSemibold.Height + 2), T.Text, Draw.Line);
            y += Fonts.UiSemibold.Height + Dpi.S(6);
            Draw.Text(g, UsageText.Question, Fonts.Ui, new Rectangle(TextX, y, tw, TextH(Width) + 2), T.Text2, Draw.Wrap);
        }
    }
}
