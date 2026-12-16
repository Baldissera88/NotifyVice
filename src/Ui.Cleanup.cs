namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Windows.Forms;

    // A muted line of text that follows the theme.
    public sealed class NoteLabel : Label, IThemed
    {
        public void ApplyTheme(Theme t)
        {
            BackColor = t.Bg;
            ForeColor = t.Text3;
        }
    }

    // Lists the expired messages of the tenant with a tick box each, and lets the user delete them from Intune.
    public sealed class CleanupDialog : Form
    {
        sealed class Item
        {
            public Sent Sent;
            public bool Ticked = true;
        }

        public readonly List<Sent> Chosen = new List<Sent>();
        readonly Theme theme;
        readonly Table<Item> table = new Table<Item>();
        readonly List<Item> items = new List<Item>();
        readonly Label note = new Label();
        readonly FlatButton bOk = new FlatButton("Delete from Intune", Glyphs3.Delete);
        readonly FlatButton bCancel = new FlatButton("Cancel", null);
        readonly FlatButton bAll = new FlatButton("Select all", null);
        readonly FlatButton bNone = new FlatButton("Select none", null);

        public CleanupDialog(Theme t, List<Sent> expired, string tenantLabel, bool demo)
        {
            theme = t;
            Text = "Clean up expired messages";
            Font = Fonts.Ui;
            Icon = Program.AppIcon();
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            MaximizeBox = false;
            KeyPreview = true;
            Size = new Size(Dpi.S(860), Dpi.S(560));
            MinimumSize = new Size(Dpi.S(620), Dpi.S(380));
            BackColor = t.Bg;
            ForeColor = t.Text;
            Padding = new Padding(Dpi.S(16));
            foreach (Sent s in expired)
            {
                Item i = new Item();
                i.Sent = s;
                items.Add(i);
            }

            Label intro = new Label();
            intro.Dock = DockStyle.Top;
            intro.Height = Dpi.S(56);
            intro.ForeColor = t.Text2;
            intro.Text = demo
                ? "These messages have expired. This is the made-up tenant, so they are deleted from its memory only. Nothing else is changed."
                : "These messages of " + tenantLabel + " have expired. NotifyVice reads the results of each one a last time and keeps them on this PC, then deletes the remediation from Intune. " +
                  "The message stays in the Sent list, greyed, with its results. A deletion in Intune cannot be undone.";

            table.Col("Delete", 64, delegate (Item i) { return i.Ticked ? "✓" : ""; });
            table.Col("Title", 280, delegate (Item i) { return i.Sent.Title; }).Fill = true;
            table.Col("Sent", 130, delegate (Item i) { return Txt.LocalShort(i.Sent.CreatedUtc); });
            table.Col("Expired", 130, delegate (Item i) { return Txt.LocalShort(Cleanup.ExpiresOf(i.Sent)); });
            table.Col("Results", 200, delegate (Item i) { return i.Sent.ReceiptsRead ? i.Sent.Summary : "Read when it is deleted"; }).Fill = true;
            table.MultiSelect = true;
            table.EmptyText = "No messages have expired.";
            table.ForeColor = delegate (Item i) { return i.Ticked ? Color.Empty : theme.Text3; };
            table.ApplyTheme(t);
            table.Grid.CellMouseClick += delegate (object s, DataGridViewCellMouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left && e.ColumnIndex == 0 && e.RowIndex >= 0 && e.RowIndex < table.Rows.Count) Toggle(new List<Item> { table.Rows[e.RowIndex] });
            };
            table.Grid.CellDoubleClick += delegate (object s, DataGridViewCellEventArgs e)
            {
                if (e.ColumnIndex != 0 && e.RowIndex >= 0 && e.RowIndex < table.Rows.Count) Toggle(new List<Item> { table.Rows[e.RowIndex] });
            };
            table.Grid.KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.KeyCode != Keys.Space) return;
                e.Handled = true;
                e.SuppressKeyPress = true;
                Toggle(table.SelectedItems);
            };
            table.SetRows(new List<Item>(items));
            Panel card = new Panel();
            card.Dock = DockStyle.Fill;
            card.Padding = new Padding(1);
            card.BackColor = t.Divider;
            table.Grid.Dock = DockStyle.Fill;
            card.Controls.Add(table.Grid);

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = Dpi.S(56);
            bottom.Padding = new Padding(0, Dpi.S(14), 0, 0);
            note.Dock = DockStyle.Fill;
            note.TextAlign = ContentAlignment.MiddleLeft;
            note.ForeColor = t.Text3;
            note.AutoEllipsis = true;
            bOk.Primary = true;
            bOk.Dock = DockStyle.Right;
            bOk.AutoWidth();
            bOk.ApplyTheme(t);
            bOk.Click += Safe.Wrap(delegate { Accept(); });
            bCancel.Dock = DockStyle.Right;
            bCancel.Width = Dpi.S(96);
            bCancel.ApplyTheme(t);
            bCancel.Click += delegate { Close(); };
            foreach (FlatButton b in new FlatButton[] { bAll, bNone })
            {
                b.Compact = true;
                b.AutoWidth();
                b.Dock = DockStyle.Left;
                b.ApplyTheme(t);
            }
            bAll.Click += Safe.Wrap(delegate { SetAll(true); });
            bNone.Click += Safe.Wrap(delegate { SetAll(false); });
            Panel gap = new Panel();
            gap.Dock = DockStyle.Right;
            gap.Width = Dpi.S(8);
            Panel gapLeft = new Panel();
            gapLeft.Dock = DockStyle.Left;
            gapLeft.Width = Dpi.S(8);
            bottom.Controls.Add(note);
            bottom.Controls.Add(bNone);
            bottom.Controls.Add(gapLeft);
            bottom.Controls.Add(bAll);
            bottom.Controls.Add(bCancel);
            bottom.Controls.Add(gap);
            bottom.Controls.Add(bOk);
            note.Padding = new Padding(Dpi.S(12), 0, 0, 0);

            Panel spacer = new Panel();
            spacer.Dock = DockStyle.Top;
            spacer.Height = Dpi.S(10);
            Controls.Add(card);
            Controls.Add(spacer);
            Controls.Add(intro);
            Controls.Add(bottom);
            HandleCreated += delegate { Draw.TitleBar(Handle, theme); };
            Shown += delegate { table.Grid.Focus(); };
            Redraw();
        }

        void Toggle(List<Item> list)
        {
            if (list == null || list.Count == 0) return;
            // Ticked rows are unticked together; otherwise the rows are ticked.
            bool allOn = true;
            foreach (Item i in list) if (!i.Ticked) allOn = false;
            foreach (Item i in list) i.Ticked = !allOn;
            Redraw();
        }

        void SetAll(bool on)
        {
            foreach (Item i in items) i.Ticked = on;
            Redraw();
        }

        void Redraw()
        {
            int n = 0;
            foreach (Item i in items) if (i.Ticked) n++;
            bOk.Enabled = n > 0;
            note.Text = n + " of " + Txt.Plural(items.Count, "message", "messages") + " ticked.";
            table.Grid.Invalidate();
        }

        void Accept()
        {
            Chosen.Clear();
            foreach (Item i in items) if (i.Ticked) Chosen.Add(i.Sent);
            if (Chosen.Count == 0) return;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override bool ProcessCmdKey(ref System.Windows.Forms.Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { Close(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    // Clean up expired messages: the window, the automatic clean-up and the messages that are kept after it.
    public sealed partial class MainForm
    {
        readonly FlatButton bCleanup = new FlatButton("Clean up expired…", Glyphs3.Delete);
        readonly NoteLabel cleanupNote = new NoteLabel();
        // The tenants the automatic clean-up has looked at in this run: once each.
        readonly HashSet<string> cleanedTenants = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // The tenant whose automatic clean-up waits for NotifyVice to stop being busy.
        string pendingCleanupKey;

        partial void AddCleanupBar(Control host)
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = Dpi.S(40);
            bar.Padding = new Padding(0, 0, 0, Dpi.S(8));
            cleanupNote.Dock = DockStyle.Fill;
            cleanupNote.TextAlign = ContentAlignment.MiddleLeft;
            cleanupNote.AutoEllipsis = true;
            bCleanup.Compact = true;
            bCleanup.AutoWidth();
            bCleanup.Dock = DockStyle.Right;
            bCleanup.Enabled = false;
            bCleanup.Click += Safe.Wrap(delegate { OpenCleanup(); });
            Tip(bCleanup, "Delete the messages that have expired from Intune. The results are kept on this PC.");
            bar.Controls.Add(cleanupNote);
            bar.Controls.Add(bCleanup);
            host.Controls.Add(bar);
            bars.Add(bar);
            themed.Add(bCleanup);
            themed.Add(cleanupNote);
        }

        // The line above the list, and whether the button can be used.
        partial void RefreshCleanup()
        {
            ITenantApi api = Api;
            int n = Cleanup.Expired(sent, DateTime.UtcNow).Count;
            int days = Cleanup.Days(new PrefsSettingStore(), NotifyPolicy.Live);
            string auto = days > 0 ? "Expired messages are deleted from Intune " + Txt.Plural(days, "day", "days") + " after they expire." : "The automatic clean-up is off.";
            cleanupNote.Text = (n > 0 ? Txt.Plural(n, "message has", "messages have") + " expired. " : "") + auto + " Settings > New messages.";
            bCleanup.Enabled = api != null && !busy && n > 0;
        }

        // The Delete button of a message that was deleted from Intune only removes it from the list.
        partial void SentButtons(Sent s)
        {
            bool kept = s != null && s.Deleted;
            string text = kept ? "Remove from this list" : "Delete";
            if (bDelete.Text != text) bDelete.Text = text;
            Tip(bDelete, kept ? "Remove the copy of this message and its results from this PC. Nothing changes in Intune." : "Delete the remediation from Intune. The results are kept on this PC.");
        }

        void OpenCleanup()
        {
            ITenantApi api = Api;
            if (api == null || tenant == null)
            {
                Status("Sign in to clean up expired messages.");
                return;
            }
            if (busy)
            {
                Status("Wait until NotifyVice has finished, then clean up.");
                return;
            }
            List<Sent> expired = Cleanup.Expired(sent, DateTime.UtcNow);
            if (expired.Count == 0)
            {
                Status("No message in " + api.Label + " has expired.");
                return;
            }
            List<Sent> chosen;
            using (CleanupDialog d = new CleanupDialog(theme, expired, api.Label, demo))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                chosen = new List<Sent>(d.Chosen);
            }
            if (chosen.Count == 0 || busy || Api != api) return;
            Count("delete");
            string key = tenant.Key;
            bool isDemo = demo;
            CleanupResult res = null;
            Background("Cleaning up expired messages…", delegate
            {
                res = Engine.DeleteExpired(api, key, chosen, 0, false, delegate (string t) { Ui(delegate { Status(t); }); }, closing, isDemo);
            }, delegate { CleanupDone(key, res, false); });
        }

        // After a clean-up: the deleted messages are shown from the copy on this PC.
        void CleanupDone(string key, CleanupResult res, bool automatic)
        {
            if (res == null || tenant == null || tenant.Key != key) return;
            List<Sent> still = new List<Sent>();
            foreach (Sent s in sent)
            {
                if (s.Deleted) continue;
                if (!res.Deleted.Contains(s.ScriptId)) still.Add(s);
                else if (demo && !demoArchive.Contains(s)) demoArchive.Add(s);
            }
            BindSent(still, null);
            string text = res.Deleted.Count > 0 ? (automatic ? Cleanup.CleanedText(res.Deleted.Count) : Cleanup.DeletedText(res.Deleted.Count)) : "";
            if (res.Failed.Count > 0)
            {
                string why = "";
                foreach (string v in res.Failed.Values) { why = v; break; }
                text += (text.Length > 0 ? " " : "") + Txt.Plural(res.Failed.Count, "message was", "messages were") + " kept in Intune: " + Txt.Short(why, 120);
            }
            if (res.NotMarked.Count > 0) text += (text.Length > 0 ? " " : "") + Txt.Plural(res.NotMarked.Count, "message", "messages") + " could not be marked as deleted on this PC, so " + (res.NotMarked.Count == 1 ? "it" : "they") + " may be missing from the list. The results are kept.";
            if (text.Length == 0) text = "Nothing was deleted.";
            Status(text);
        }

        // After a read of the sent list: deletes the messages that expired long enough ago, as Settings says.
        // Only for the tenant that is open and signed in, once per tenant per run, never while NotifyVice is busy, never in the
        // made-up tenant and never in a screenshot run. Only remediations NotifyVice made are touched (see Cleanup and Engine.DeleteExpired).
        partial void AutoCleanup(List<Sent> hist)
        {
            ITenantApi api = Api;
            if (api == null || tenant == null || hist == null || lost || demo || startedDemo) return;
            if (Prefs.ReadOnly || ShellHostStart.Shot || Program.Start.Shot != null) return;
            string key = tenant.Key;
            if (cleanedTenants.Contains(key)) return;
            int days = Cleanup.Days(new PrefsSettingStore(), NotifyPolicy.Live);
            if (days <= 0) return;
            if (busy)
            {
                // Run it when the current work is done. The same safeguards apply then.
                pendingCleanupKey = key;
                return;
            }
            pendingCleanupKey = null;
            cleanedTenants.Add(key);
            List<Sent> due = Cleanup.Due(hist, days, DateTime.UtcNow);
            if (due.Count == 0) return;
            CleanupResult res = null;
            Background("Cleaning up expired messages…", delegate
            {
                res = Engine.DeleteExpired(api, key, due, days, true, delegate (string t) { Ui(delegate { Status(t); }); }, closing);
            }, delegate { CleanupDone(key, res, true); });
        }

        // Called when NotifyVice stops being busy: runs the automatic clean-up that was waiting for it.
        partial void RunPendingCleanup()
        {
            string key = pendingCleanupKey;
            if (key == null) return;
            BeginInvoke((MethodInvoker)delegate
            {
                try
                {
                    if (pendingCleanupKey != key || busy || tenant == null || tenant.Key != key) return;
                    pendingCleanupKey = null;
                    List<Sent> live = new List<Sent>();
                    foreach (Sent s in sent) if (!s.Deleted) live.Add(s);
                    AutoCleanup(live);
                }
                catch (Exception ex) { Safe.Report(ex); }
            });
        }

        partial void RemoveFromList(Sent s)
        {
            if (busy || tenant == null) return;
            if (MessageBox.Show(this, "Remove \"" + Txt.Short(s.Title, 80) + "\" from this list?\n\nIt was deleted from Intune. The copy of the message and its results on this PC is deleted. Nothing changes in Intune.", "NotifyVice", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK) return;
            ITenantApi api = Api;
            if (demo) demoArchive.Remove(s);
            else Engine.RemoveArchived(api != null ? api.Label : tenant.Label, tenant.Key, s);
            sent.Remove(s);
            messages.SetRows(new List<Sent>(sent));
            tabs.SetText(TabSent, "Sent (" + sent.Count + ")");
            MessageSelected(false);
            Status("Removed from this list.");
        }
    }
}
