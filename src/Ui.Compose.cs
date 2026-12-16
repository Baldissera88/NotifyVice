namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Drawing.Drawing2D;
    using System.Windows.Forms;

    // A scrolling column of cards inside the main window, laid out like the settings pages.
    public sealed class ColumnPanel : Panel, IThemed
    {
        readonly Panel col = new Panel();
        readonly List<Control> items = new List<Control>();
        readonly List<Control> hidden = new List<Control>();
        Theme theme = Theme.Light();

        // Control.Visible is false while the tab is hidden, so the column keeps its own list.
        public void SetShown(Control c, bool on)
        {
            if (on) hidden.Remove(c);
            else if (!hidden.Contains(c)) hidden.Add(c);
            c.Visible = on;
        }

        public ColumnPanel()
        {
            AutoScroll = true;
            HorizontalScroll.Enabled = false;
            HorizontalScroll.Visible = false;
            Controls.Add(col);
            Resize += delegate { Relayout(); };
        }

        public void Add(Control c)
        {
            items.Add(c);
            col.Controls.Add(c);
            IThemed th = c as IThemed;
            if (th != null) th.ApplyTheme(theme);
            HookWheel(c);
        }

        public void Relayout()
        {
            int pad = Dpi.S(4);
            // The full width is known only after the scroll bar is shown or hidden, so measure first with all of it.
            int full = ClientSize.Width + (VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0);
            int w = Math.Max(Dpi.S(240), full - pad * 2);
            if (Place(w, false) + Dpi.S(12) > ClientSize.Height) w = Math.Max(Dpi.S(240), full - SystemInformation.VerticalScrollBarWidth - pad * 2);
            col.SuspendLayout();
            int y = Place(w, true);
            col.ResumeLayout(true);
            col.SetBounds(pad, AutoScrollPosition.Y, w, y + Dpi.S(12));
            foreach (Control c in items) c.Invalidate();
        }

        int Place(int w, bool set)
        {
            int y = 0;
            foreach (Control c in items)
            {
                if (hidden.Contains(c)) continue;
                IMeasured m = c as IMeasured;
                int h = m != null ? m.Measure(w) : c.Height;
                if (c is SectionTitle && y > 0) y += Dpi.S(8);
                if (set) c.SetBounds(0, y, w, h);
                y += h + (c is SectionTitle ? Dpi.S(2) : Dpi.S(6));
            }
            return y;
        }

        public void ApplyTheme(Theme t)
        {
            theme = t;
            BackColor = col.BackColor = t.Bg;
            foreach (Control c in items) { IThemed th = c as IThemed; if (th != null) th.ApplyTheme(t); }
        }

        void HookWheel(Control c)
        {
            if (c is NumericUpDown || c is DateTimePicker) return;
            TextBox tb = c as TextBox;
            if (tb != null && tb.Multiline) return;
            c.MouseWheel += delegate (object s, MouseEventArgs e)
            {
                if (s == this) return;
                HandledMouseEventArgs h = e as HandledMouseEventArgs;
                if (h != null) h.Handled = true;
                int y = -AutoScrollPosition.Y - e.Delta / 120 * Dpi.S(80);
                AutoScrollPosition = new Point(0, Math.Max(0, y));
            };
            foreach (Control k in c.Controls) HookWheel(k);
        }
    }

    // A card with a title and hint above an editor that takes the full width.
    public sealed class EditorRow : Panel, IThemed, IMeasured
    {
        Theme theme = Theme.Light();
        public string Title, Hint;
        public readonly Control Editor;
        readonly int editorHeight;

        public EditorRow(string title, string hint, Control editor, int height)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Title = title;
            Hint = hint;
            Editor = editor;
            editorHeight = height;
            Controls.Add(editor);
        }

        int Pad
        {
            get { return Dpi.S(16); }
        }

        int TextH(int width)
        {
            int h = Fonts.UiSemibold.Height;
            if (!string.IsNullOrEmpty(Hint)) h += Dpi.S(2) + Draw.WrapHeight(Hint, Fonts.Small, width - Pad * 2);
            return h;
        }

        public int Measure(int width)
        {
            return Pad + TextH(width) + Dpi.S(8) + editorHeight + Pad;
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            Editor.SetBounds(Pad, Pad + TextH(Width) + Dpi.S(8), Width - Pad * 2, editorHeight);
        }

        public void ApplyTheme(Theme t)
        {
            theme = t;
            BackColor = t.Card;
            IThemed th = Editor as IThemed;
            if (th != null) th.ApplyTheme(t);
            else Recolor(Editor, t);
            Invalidate();
        }

        public static void Recolor(Control c, Theme t)
        {
            if (c is TextBox || c is NumericUpDown || c is ComboBox)
            {
                c.BackColor = t.Field;
                c.ForeColor = t.Text;
            }
            else if (c is IThemed) ((IThemed)c).ApplyTheme(t);
            else if (c is Panel || c is FlowLayoutPanel || c is Label)
            {
                c.BackColor = t.Card;
                c.ForeColor = t.Text2;
            }
            foreach (Control k in c.Controls) Recolor(k, t);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : theme.Bg);
            Draw.Card(g, ClientRectangle, theme);
            int w = Width - Pad * 2;
            Draw.Text(g, Title, Fonts.UiSemibold, new Rectangle(Pad, Pad, w, Fonts.UiSemibold.Height), theme.Text, Draw.Line);
            if (!string.IsNullOrEmpty(Hint))
            {
                int hh = Draw.WrapHeight(Hint, Fonts.Small, w);
                Draw.Text(g, Hint, Fonts.Small, new Rectangle(Pad, Pad + Fonts.UiSemibold.Height + Dpi.S(2), w, hh + 2), theme.Text3, Draw.Wrap);
            }
        }
    }

    // Shows how the message looks on a device: a Windows notification, or the window that must be confirmed.
    public sealed class PreviewCard : FlatControl
    {
        public Message Message = new Message();
        Image icon, banner;
        byte[] iconData, bannerData;

        public void SetImages(byte[] i, byte[] b)
        {
            if (i != iconData)
            {
                if (icon != null) icon.Dispose();
                icon = null;
                iconData = i;
                try { icon = Brand.Load(i); } catch (Exception) { }
            }
            if (b != bannerData)
            {
                if (banner != null) banner.Dispose();
                banner = null;
                bannerData = b;
                try { banner = Brand.Load(b); } catch (Exception) { }
            }
        }

        static void Cover(Graphics g, Image img, Rectangle dst)
        {
            GraphicsState st = g.Save();
            g.SetClip(dst);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            float scale = Math.Max((float)dst.Width / img.Width, (float)dst.Height / img.Height);
            int w = (int)Math.Ceiling(img.Width * scale), h = (int)Math.Ceiling(img.Height * scale);
            g.DrawImage(img, dst.X + (dst.Width - w) / 2, dst.Y + (dst.Height - h) / 2, w, h);
            g.Restore(st);
        }

        static void Round(Graphics g, Image img, Rectangle dst)
        {
            GraphicsState st = g.Save();
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(dst);
                g.SetClip(p);
                g.DrawImage(img, dst);
            }
            g.Restore(st);
        }

        public PreviewCard()
        {
            TabStop = false;
            SetStyle(ControlStyles.Selectable, false);
        }

        static Color SeverityColor(Severity s)
        {
            switch (s)
            {
                case Severity.Warning: return Theme.Hex(0x9D5D00);
                case Severity.Urgent: return Theme.Hex(0xC42B1C);
                default: return Theme.Hex(0x005FB8);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(T.Bg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Message m = Message;
            string title = m.Title.Trim().Length > 0 ? m.Title.Trim() : "Title";
            string body = m.Body.Trim().Length > 0 ? m.Body.Trim() : "The message the user reads.";
            string sender = m.Sender.Trim().Length > 0 ? m.Sender.Trim() : "IT";
            bool link = m.LinkUrl.Trim().Length > 0;
            string linkText = m.LinkText.Trim().Length > 0 ? m.LinkText.Trim() : "Open link";
            int pad = Dpi.S(16);
            int cw = Math.Min(Width - Dpi.S(8), Dpi.S(m.Display == Display.Window ? 460 : 380));
            int x = (Width - cw) / 2;
            int y = Dpi.S(8);

            if (m.Display == Display.Notification)
            {
                // Like a Windows 11 notification, in the Windows colours of the theme.
                bool dark = T.IsDark;
                Color bg = dark ? Theme.Hex(0x2C2C2C) : Theme.Hex(0xF9F9F9);
                Color fg = dark ? Color.White : Theme.Hex(0x1B1B1B);
                Color fg2 = dark ? Theme.Hex(0xCFCFCF) : Theme.Hex(0x5C5C5C);
                Color btn = dark ? Theme.Hex(0x3A3A3A) : Color.White;
                Color stroke = dark ? Theme.Hex(0x1A1A1A) : Theme.Hex(0xE0E0E0);
                int tw = cw - pad * 2;
                int bodyMax = Fonts.Ui.Height * 4;
                int bh = Math.Min(bodyMax, Draw.WrapHeight(body, Fonts.Ui, tw));
                int th = Math.Min(Fonts.UiSemibold.Height * 2, Draw.WrapHeight(title, Fonts.UiSemibold, tw));
                int heroH = banner != null ? (cw - Dpi.S(16)) * 180 / 364 + Dpi.S(8) : 0;
                int h = pad + heroH + Fonts.Small.Height + Dpi.S(12) + th + Dpi.S(4) + bh + Dpi.S(16) + Dpi.S(32) + pad;
                Rectangle card = new Rectangle(x, y, cw, h);
                Shapes.Fill(g, card, Dpi.S(8), bg);
                Shapes.Stroke(g, card, Dpi.S(8), stroke, 1f);
                int cy = y + pad;
                if (banner != null)
                {
                    Rectangle hero = new Rectangle(x + Dpi.S(8), y + Dpi.S(8), cw - Dpi.S(16), heroH - Dpi.S(8));
                    using (GraphicsPath hp = Shapes.Round(hero, Dpi.S(4)))
                    {
                        GraphicsState hs = g.Save();
                        g.SetClip(hp);
                        Cover(g, banner, hero);
                        g.Restore(hs);
                    }
                    cy = hero.Bottom + pad;
                }
                Rectangle iconBox = new Rectangle(x + pad, cy, Dpi.S(16), Dpi.S(16));
                if (icon != null) g.DrawImage(icon, iconBox);
                else
                {
                    Shapes.Fill(g, iconBox, Dpi.S(3), SeverityColor(m.Severity));
                    if (Fonts.IconsSmall != null) TextRenderer.DrawText(g, Glyphs3.Bell, Fonts.IconsSmall, iconBox, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
                Draw.Text(g, sender, Fonts.Small, new Rectangle(x + pad + Dpi.S(24), cy, tw - Dpi.S(24), Dpi.S(16)), fg2, Draw.Line);
                if (m.Severity == Severity.Urgent)
                {
                    string tag = "Important";
                    int tgw = Draw.Measure(tag, Fonts.SmallSemibold).Width + Dpi.S(12);
                    Rectangle tr = new Rectangle(x + cw - pad - tgw, cy - Dpi.S(2), tgw, Dpi.S(20));
                    Shapes.Fill(g, tr, Dpi.S(4), SeverityColor(m.Severity));
                    Draw.Text(g, tag, Fonts.SmallSemibold, tr, Color.White, Draw.Line | TextFormatFlags.HorizontalCenter);
                }
                cy += Fonts.Small.Height + Dpi.S(12);
                Draw.Text(g, title, Fonts.UiSemibold, new Rectangle(x + pad, cy, tw, th + 2), fg, Draw.Wrap | TextFormatFlags.EndEllipsis);
                cy += th + Dpi.S(4);
                Draw.Text(g, body, Fonts.Ui, new Rectangle(x + pad, cy, tw, bh + 2), fg2, Draw.Wrap | TextFormatFlags.EndEllipsis);
                cy += bh + Dpi.S(16);
                int buttons = link ? 2 : 1;
                int gap = Dpi.S(8);
                int bw = (tw - gap * (buttons - 1)) / buttons;
                for (int i = 0; i < buttons; i++)
                {
                    Rectangle br = new Rectangle(x + pad + i * (bw + gap), cy, bw, Dpi.S(32));
                    Shapes.Fill(g, br, Dpi.S(4), btn);
                    Shapes.Stroke(g, br, Dpi.S(4), stroke, 1f);
                    Draw.Text(g, link && i == 0 ? linkText : "OK", Fonts.Ui, br, fg, Draw.Line | TextFormatFlags.HorizontalCenter);
                }
                y += h + Dpi.S(14);
                string note = Draw.WrapHeight(body, Fonts.Ui, tw) > bodyMax ? "A notification shows about four lines of text. Show it as a window for longer messages." :
                    m.Severity == Severity.Information ? "Goes to the notification center after a few seconds." : "Stays on screen until the user closes it" + (m.Severity == Severity.Urgent ? ", and can break through do not disturb on Windows 11." : ".");
                Draw.Text(g, note, Fonts.Small, new Rectangle(x, y, cw, Draw.WrapHeight(note, Fonts.Small, cw) + 2), note.StartsWith("A notification") ? T.WarnFg : T.Text3, Draw.Wrap | TextFormatFlags.HorizontalCenter);
            }
            else
            {
                // The window the script shows, in the colours of the chosen style, as in DeviceScript.
                ConfirmPalette p = ConfirmPalette.For(m.Style, T.IsDark, m.Severity);
                int ww = cw, inner = ww - Dpi.S(24) * 2;
                int bodyH = Math.Max(Fonts.Ui.Height * 4, Math.Min(Fonts.Ui.Height * 8, Draw.WrapHeight(body, Fonts.Ui, inner - Dpi.S(24))));
                int top = banner != null ? ww * 150 / 560 : 0;
                int h = Dpi.S(4) + top + Dpi.S(18) + Dpi.S(28) + Dpi.S(10) + Fonts.Title.Height + Dpi.S(10) + bodyH + Dpi.S(28) + Dpi.S(22) + Dpi.S(40) + Dpi.S(24);
                Rectangle win = new Rectangle(x, y, ww, h);
                using (SolidBrush b = new SolidBrush(p.Bg)) g.FillRectangle(b, win);
                using (Pen pen = new Pen(p.Border)) g.DrawRectangle(pen, win.X, win.Y, win.Width - 1, win.Height - 1);
                using (SolidBrush b = new SolidBrush(p.Severity)) g.FillRectangle(b, x, y, ww, Dpi.S(4));
                if (banner != null) Cover(g, banner, new Rectangle(x + 1, y + Dpi.S(4), ww - 2, top));
                int cy = y + Dpi.S(4) + top + Dpi.S(18);
                int lx = x + Dpi.S(24);
                if (icon != null) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(icon, new Rectangle(lx, cy, Dpi.S(28), Dpi.S(28))); }
                else if (Fonts.Icons != null) TextRenderer.DrawText(g, m.Severity == Severity.Information ? Glyphs.Info : Glyphs3.Warning, Fonts.Icons, new Rectangle(lx, cy, Dpi.S(28), Dpi.S(28)), p.Severity, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                Draw.Text(g, sender, Fonts.Ui, new Rectangle(lx + Dpi.S(32), cy, inner - Dpi.S(150), Dpi.S(28)), p.Text3, Draw.Line);
                string label = m.Severity.ToString();
                Rectangle pill = new Rectangle(x + ww - Dpi.S(24) - Dpi.S(100), cy + Dpi.S(2), Dpi.S(100), Dpi.S(24));
                using (SolidBrush b = new SolidBrush(p.Severity)) g.FillRectangle(b, pill);
                Draw.Text(g, label, Fonts.SmallSemibold, pill, p.OnSeverity, Draw.Line | TextFormatFlags.HorizontalCenter);
                cy += Dpi.S(28) + Dpi.S(10);
                Draw.Text(g, title, Fonts.Title, new Rectangle(lx, cy, inner, Fonts.Title.Height), p.Text, Draw.Line);
                cy += Fonts.Title.Height + Dpi.S(10);
                Rectangle card = new Rectangle(lx, cy, inner, bodyH + Dpi.S(28));
                using (SolidBrush b = new SolidBrush(p.Card)) g.FillRectangle(b, card);
                Draw.Text(g, body, Fonts.Ui, new Rectangle(lx + Dpi.S(16), cy + Dpi.S(14), inner - Dpi.S(24), bodyH), p.Text2, Draw.Wrap | TextFormatFlags.EndEllipsis);
                cy += card.Height + Dpi.S(22);
                if (link) Draw.Text(g, linkText, Fonts.Ui, new Rectangle(lx, cy, inner / 2, Dpi.S(40)), p.Severity, Draw.Line);
                string ok = "OK, I have read it";
                int bw = Math.Max(Dpi.S(180), Draw.Measure(ok, Fonts.UiSemibold).Width + Dpi.S(32));
                Rectangle br = new Rectangle(x + ww - Dpi.S(24) - bw, cy, bw, Dpi.S(40));
                using (SolidBrush b = new SolidBrush(p.Severity)) g.FillRectangle(b, br);
                Draw.Text(g, ok, Fonts.UiSemibold, br, p.OnSeverity, Draw.Line | TextFormatFlags.HorizontalCenter);
                y += h + Dpi.S(14);
                string note = "Stays on top of other windows until the user presses the button, for up to " + m.WaitMinutes + " minutes. It can be moved, but not closed another way. NotifyVice shows who confirmed it.";
                Draw.Text(g, note, Fonts.Small, new Rectangle(x, y, cw, Draw.WrapHeight(note, Fonts.Small, cw) + 2), T.Text3, Draw.Wrap | TextFormatFlags.HorizontalCenter);
            }
        }
    }
}
