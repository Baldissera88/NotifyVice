namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Drawing.Drawing2D;
    using System.Windows.Forms;

    // Shows a picture scaled to fit, or a placeholder text.
    public sealed class ImageBox : FlatControl
    {
        Image image;
        public string Placeholder = "None";
        public bool Round;

        public ImageBox()
        {
            TabStop = false;
            SetStyle(ControlStyles.Selectable, false);
        }

        public void SetImage(byte[] data)
        {
            if (image != null) image.Dispose();
            image = null;
            try { image = Brand.Load(data); } catch (Exception) { }
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && image != null) image.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : T.Card);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            if (image == null)
            {
                using (Pen p = new Pen(T.Divider)) { p.DashStyle = DashStyle.Dash; g.DrawRectangle(p, r); }
                Draw.Text(g, Placeholder, Fonts.Small, r, T.Text3, Draw.Line | TextFormatFlags.HorizontalCenter);
                return;
            }
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = Math.Min((float)Width / image.Width, (float)Height / image.Height);
            int w = (int)(image.Width * scale), h = (int)(image.Height * scale);
            Rectangle dst = new Rectangle((Width - w) / 2, (Height - h) / 2, w, h);
            if (Round)
            {
                using (GraphicsPath p = new GraphicsPath())
                {
                    p.AddEllipse(dst);
                    g.SetClip(p);
                    g.DrawImage(image, dst);
                    g.ResetClip();
                }
            }
            else g.DrawImage(image, dst);
        }
    }

    // The brands in the brand folder.
    public sealed class BrandsDialog : PageForm
    {
        List<Brand> list;
        public bool Changed;

        public BrandsDialog(Theme t) : base("Brands", t)
        {
            Size = new Size(Dpi.S(780), Dpi.S(640));
            FlatButton bAdd = new FlatButton("Add brand", Glyphs3.Add);
            bAdd.Dock = DockStyle.Left;
            bAdd.ApplyTheme(t);
            bAdd.Click += Safe.Wrap(delegate { Edit(null); });
            footer.Controls.Add(bAdd);
            Fill();
        }

        void Fill()
        {
            list = Brand.LoadAll(Brand.Root);
            Clear();
            Add(new SectionTitle("Brands"));
            if (list.Count == 0) Add(new SettingRow(Glyphs2.Palette, "No brands yet", "A brand is a sender name, an icon and a banner, such as Contoso IT, Security or Service desk. The team picks one for each message.", null));
            foreach (Brand b in list)
            {
                Brand x = b;
                FlatButton bEdit = SmallButton("Change", delegate { Edit(x); });
                FlatButton bRemove = SmallButton("Remove", delegate
                {
                    if (MessageBox.Show(this, "Remove the brand " + x.Name + "?\n\nMessages that were sent with it are not changed.", "NotifyVice", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
                    try { Brand.Remove(x.Folder); }
                    catch (Exception ex) { MessageBox.Show(this, ex.Message, "NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                    Changed = true;
                    Fill();
                });
                Add(new SettingRow(Glyphs2.Palette, x.Name, x.Describe(), new ButtonStrip(bEdit, bRemove)));
            }
            Add(new SectionTitle("About"));
            SettingRow where = new SettingRow(Glyphs2.Folder, "Brand folder", Brand.Root + "\nSet a shared folder in Settings, such as a synced Teams or OneDrive folder, so the whole team uses the same brands.", null);
            where.MonoDesc = true;
            Add(where);
            if (IsHandleCreated) Relayout();
        }

        void Edit(Brand existing)
        {
            using (BrandDialog d = new BrandDialog(theme, existing))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
            }
            Changed = true;
            Fill();
        }
    }

    public sealed class BrandDialog : PageForm
    {
        readonly Brand brand = new Brand();
        readonly string oldFolder;
        readonly TextBox name = Box(), sender = Box();
        readonly ImageBox icon = new ImageBox(), banner = new ImageBox();
        readonly SettingRow iconRow, bannerRow;
        readonly FlatButton bSave = new FlatButton("Save", null);

        public BrandDialog(Theme t, Brand existing) : base(existing == null ? "Add brand" : "Change " + existing.Name, t)
        {
            Size = new Size(Dpi.S(760), Dpi.S(660));
            if (existing != null)
            {
                brand.Name = existing.Name;
                brand.Sender = existing.Sender;
                brand.Icon = existing.Icon;
                brand.Banner = existing.Banner;
                oldFolder = existing.Folder;
            }
            name.Text = brand.Name;
            sender.Text = brand.Sender;
            name.HandleCreated += delegate { MainForm.Cue(name, "Service desk"); };
            sender.HandleCreated += delegate { MainForm.Cue(sender, "Contoso IT"); };
            foreach (TextBox b in new TextBox[] { name, sender }) { b.BackColor = t.Field; b.ForeColor = t.Text; }

            icon.Size = new Size(Dpi.S(64), Dpi.S(64));
            icon.Round = true;
            banner.Size = new Size(Dpi.S(182), Dpi.S(90));
            icon.ApplyTheme(t);
            banner.ApplyTheme(t);

            Add(new SectionTitle("Brand"));
            Add(new SettingRow(Glyphs3.Edit, "Name", "What the team picks in Compose.", name));
            Add(new SettingRow(Glyphs3.Bell, "Sender", "Shown as the sender of the message. Leave empty to keep the sender of the tenant.", sender));
            Add(new SectionTitle("Pictures"));
            ButtonStrip iconStrip = new ButtonStrip(SmallButton("Choose", delegate { Pick(true); }), SmallButton("Clear", delegate { brand.Icon = null; Show(); }), icon);
            ButtonStrip bannerStrip = new ButtonStrip(SmallButton("Choose", delegate { Pick(false); }), SmallButton("Clear", delegate { brand.Banner = null; Show(); }), banner);
            Center(iconStrip);
            Center(bannerStrip);
            iconRow = new SettingRow(Glyphs3.Org, "Icon", "", iconStrip);
            bannerRow = new SettingRow(Glyphs3.Window, "Banner", "", bannerStrip);
            Add(iconRow);
            Add(bannerRow);
            Show();

            bClose.Text = "Cancel";
            bClose.Primary = false;
            bClose.ApplyTheme(t);
            bSave.Primary = true;
            bSave.Dock = DockStyle.Right;
            bSave.Width = Math.Max(bSave.Width, Dpi.S(96));
            bSave.ApplyTheme(t);
            bSave.Click += Safe.Wrap(delegate { Save(); });
            Panel gap = new Panel();
            gap.Dock = DockStyle.Right;
            gap.Width = Dpi.S(8);
            footer.Controls.Add(gap);
            footer.Controls.Add(bSave);
            footer.Controls.SetChildIndex(bSave, 0);
            footer.Controls.SetChildIndex(gap, 1);
        }

        static TextBox Box()
        {
            TextBox b = new TextBox();
            b.Width = Dpi.S(280);
            b.Font = Fonts.Ui;
            b.BorderStyle = BorderStyle.FixedSingle;
            return b;
        }

        static void Center(ButtonStrip strip)
        {
            foreach (Control c in strip.Controls) c.Top = (strip.Height - c.Height) / 2;
        }

        new void Show()
        {
            icon.SetImage(brand.Icon);
            banner.SetImage(brand.Banner);
            iconRow.Desc = "A logo, shown round in the notification and next to the sender in the window. Made " + Brand.IconSize + " x " + Brand.IconSize + " pixels." + (brand.Icon != null ? " Now " + Brand.Kb(brand.Icon.Length) + "." : "");
            bannerRow.Desc = "A wide picture across the top of the notification and the window. Cropped to " + Brand.BannerWidth + " x " + Brand.BannerHeight + " pixels, so keep the important part in the middle." + (brand.Banner != null ? " Now " + Brand.Kb(brand.Banner.Length) + "." : "");
            if (IsHandleCreated) Relayout();
        }

        void Pick(bool isIcon)
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = isIcon ? "Choose an icon" : "Choose a banner";
                d.Filter = "Pictures|*.png;*.jpg;*.jpeg;*.bmp;*.gif" + (isIcon ? ";*.ico" : "") + "|All files|*.*";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    using (Image img = Brand.LoadFile(d.FileName))
                    {
                        if (isIcon) brand.Icon = Brand.MakeIcon(img);
                        else brand.Banner = Brand.MakeBanner(img);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "That picture could not be used: " + ex.Message, "NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }
            Show();
        }

        void Save()
        {
            if (name.Text.Trim().Length == 0)
            {
                MessageBox.Show(this, "Give the brand a name.", "NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                name.Focus();
                return;
            }
            brand.Name = name.Text.Trim();
            brand.Sender = sender.Text.Trim();
            try { brand.Save(Brand.Root, oldFolder); }
            catch (Exception ex)
            {
                MessageBox.Show(this, "The brand was not saved: " + ex.Message, "NotifyVice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
