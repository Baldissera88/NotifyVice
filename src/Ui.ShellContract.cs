namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Windows.Forms;

    // What a page of the new layout gives the shell. Home is a page of its own; Compose, Devices, Sent and Activity are
    // the classic views, which the window moves into the new layout without reading anything again.
    public interface IShellPage : IThemed
    {
        string Id { get; }
        string Title { get; }
        // Dock=Fill panel.
        Control View { get; }

        void Activate(ShellContext ctx, string state);
        void Deactivate();
        // The window read something new (the tenant, the devices or the sent messages).
        void DataChanged();
        void RefreshNow();
        string SaveState();
        bool HandleKey(Keys keyData);
    }

    // Defaults for a page: everything is a no-op. Dock=Fill.
    public abstract class ShellPage : Panel, IShellPage
    {
        protected ShellContext Ctx;
        protected Theme Theme;

        protected ShellPage()
        {
            Dock = DockStyle.Fill;
            DoubleBuffered = true;
            Theme = Theme.Light();
        }

        public abstract string Id { get; }
        public abstract string Title { get; }
        public virtual Control View { get { return this; } }

        public virtual void Activate(ShellContext ctx, string state) { Ctx = ctx; }
        public virtual void Deactivate() { }
        public virtual void DataChanged() { }
        public virtual void RefreshNow() { }
        public virtual string SaveState() { return null; }
        public virtual bool HandleKey(Keys keyData) { return false; }

        public virtual void ApplyTheme(Theme t)
        {
            Theme = t;
            BackColor = t.Bg;
            ForeColor = t.Text;
            Invalidate(true);
        }
    }

    // What the shell gives every page.
    public sealed class ShellContext
    {
        public Func<Theme> Theme;
        // What Home shows, read from the window now.
        public Func<HomeModel> Home;
        // A place id: Go(ShellPlaces.Sent).
        public Action<string> Go;
        public Action<string> Status;
        // A command of the window: write, test, look, signin, addtenant, refresh, classic.
        public Action<string> Run;
        // Opens a sent message by its script id on the Sent page.
        public Action<string> OpenMessage;
    }

    // The commands a page can ask the window to run through ShellContext.Run.
    public static class ShellCommands
    {
        public const string Write = "write", Test = "test", Look = "look", SignIn = "signin", AddTenant = "addtenant", Refresh = "refresh", Classic = "classic";
    }
}
