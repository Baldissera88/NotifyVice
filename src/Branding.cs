namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Drawing.Drawing2D;
    using System.Drawing.Imaging;
    using System.IO;
    using System.Security.Cryptography;
    using System.Text;

    // A brand a team can pick for a message: the sender name, an icon and a banner.
    // The images travel inside the device script, so they are made small: they must fit in a remediation.
    public sealed class Brand
    {
        public const int IconSize = 96;
        public const int IconMaxBytes = 8 * 1024;
        public const int BannerWidth = 728, BannerHeight = 360;
        public const int BannerMaxBytes = 24 * 1024;

        public string Name = "";
        public string Sender = "";
        public byte[] Icon;
        public byte[] Banner;
        public string Folder;

        public bool HasImages
        {
            get { return Icon != null || Banner != null; }
        }

        public string Describe()
        {
            List<string> parts = new List<string>();
            if (Sender.Length > 0) parts.Add("Sender " + Sender);
            parts.Add(Icon != null ? "icon " + Kb(Icon.Length) : "no icon");
            parts.Add(Banner != null ? "banner " + Kb(Banner.Length) : "no banner");
            return string.Join(", ", parts.ToArray());
        }

        public static string Kb(int bytes)
        {
            return Math.Max(1, (bytes + 512) / 1024) + " KB";
        }

        // The name of the image file on the device: the same image is written once.
        public static string FileName(byte[] data, string ext)
        {
            if (data == null) return "";
            using (SHA256 sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(data);
                StringBuilder b = new StringBuilder();
                for (int i = 0; i < 8; i++) b.Append(h[i].ToString("x2"));
                return b.Append(ext).ToString();
            }
        }

        // ---------- images ----------

        // A square PNG icon, cropped to the middle of the picture.
        public static byte[] MakeIcon(Image src)
        {
            foreach (int size in new int[] { IconSize, 72, 64, 48 })
            {
                byte[] png = Png(Cover(src, size, size));
                if (png.Length <= IconMaxBytes) return png;
            }
            throw new InvalidOperationException("The icon is too detailed to make small enough. Try a simpler picture.");
        }

        // A JPEG banner in the shape of a notification hero image (364 x 180 at 100 %), cropped to fill it.
        public static byte[] MakeBanner(Image src)
        {
            foreach (int w in new int[] { BannerWidth, 546, 364 })
            {
                int h = w * BannerHeight / BannerWidth;
                using (Bitmap b = Cover(src, w, h))
                {
                    for (long q = 85; q >= 45; q -= 10)
                    {
                        byte[] jpg = Jpeg(b, q);
                        if (jpg.Length <= BannerMaxBytes) return jpg;
                    }
                }
            }
            throw new InvalidOperationException("The banner is too detailed to make small enough. Try a simpler picture.");
        }

        public static Image Load(byte[] data)
        {
            if (data == null) return null;
            using (MemoryStream ms = new MemoryStream(data))
            using (Image i = Image.FromStream(ms))
                return new Bitmap(i);
        }

        public static Image LoadFile(string path)
        {
            byte[] data = File.ReadAllBytes(path);
            if (data.Length > 20 * 1024 * 1024) throw new InvalidOperationException("The picture is larger than 20 MB.");
            if (path.EndsWith(".ico", StringComparison.OrdinalIgnoreCase))
            {
                using (MemoryStream ms = new MemoryStream(data))
                using (Icon ico = new Icon(ms, 256, 256))
                    return ico.ToBitmap();
            }
            return Load(data);
        }

        static Bitmap Cover(Image src, int w, int h)
        {
            Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                float scale = Math.Max((float)w / src.Width, (float)h / src.Height);
                float sw = src.Width * scale, sh = src.Height * scale;
                using (ImageAttributes a = new ImageAttributes())
                {
                    a.SetWrapMode(WrapMode.TileFlipXY);
                    g.DrawImage(src, new Rectangle((int)Math.Round((w - sw) / 2), (int)Math.Round((h - sh) / 2), (int)Math.Round(sw), (int)Math.Round(sh)), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, a);
                }
            }
            return b;
        }

        static byte[] Png(Bitmap b)
        {
            using (b)
            using (MemoryStream ms = new MemoryStream())
            {
                b.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
        }

        static byte[] Jpeg(Bitmap b, long quality)
        {
            ImageCodecInfo codec = null;
            foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders()) if (c.MimeType == "image/jpeg") codec = c;
            using (Bitmap flat = new Bitmap(b.Width, b.Height, PixelFormat.Format24bppRgb))
            using (MemoryStream ms = new MemoryStream())
            {
                using (Graphics g = Graphics.FromImage(flat))
                {
                    g.Clear(Color.White);
                    g.DrawImage(b, 0, 0, b.Width, b.Height);
                }
                using (EncoderParameters p = new EncoderParameters(1))
                {
                    p.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality);
                    flat.Save(ms, codec, p);
                }
                return ms.ToArray();
            }
        }

        // ---------- the brand folder ----------

        public static string DefaultRoot
        {
            get { return Path.Combine(ActivityLog.Folder, "Brands"); }
        }

        // A folder the team can share, such as a synced Teams or OneDrive folder, set in Settings.
        public static string Root
        {
            get
            {
                string p = Prefs.Get("BrandFolder", null);
                return string.IsNullOrEmpty(p) ? DefaultRoot : p;
            }
        }

        static string Slug(string name)
        {
            StringBuilder b = new StringBuilder();
            foreach (char c in name.Trim()) b.Append(char.IsLetterOrDigit(c) || c == '-' || c == ' ' ? c : '_');
            string s = b.ToString().Trim();
            return s.Length == 0 ? "Brand" : s.Length > 60 ? s.Substring(0, 60) : s;
        }

        public static List<Brand> LoadAll(string root)
        {
            List<Brand> list = new List<Brand>();
            try
            {
                if (!Directory.Exists(root)) return list;
                foreach (string dir in Directory.GetDirectories(root))
                {
                    Brand b = LoadOne(dir);
                    if (b != null) list.Add(b);
                }
            }
            catch (Exception) { }
            list.Sort(delegate (Brand a, Brand b) { return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase); });
            return list;
        }

        static Brand LoadOne(string dir)
        {
            try
            {
                string f = Path.Combine(dir, "brand.json");
                if (!File.Exists(f)) return null;
                Dictionary<string, object> d = Json.Parse(File.ReadAllText(f, Encoding.UTF8)) as Dictionary<string, object>;
                if (d == null) return null;
                Brand b = new Brand();
                b.Folder = dir;
                b.Name = Json.Str(d, "name") ?? Path.GetFileName(dir);
                b.Sender = Json.Str(d, "sender") ?? "";
                b.Icon = ReadLimited(Path.Combine(dir, "icon.png"), IconMaxBytes);
                b.Banner = ReadLimited(Path.Combine(dir, "banner.jpg"), BannerMaxBytes);
                return b;
            }
            catch (Exception) { return null; }
        }

        // Files in a shared folder could be changed by anyone, so they are size checked and must still be pictures.
        static byte[] ReadLimited(string path, int max)
        {
            if (!File.Exists(path)) return null;
            FileInfo fi = new FileInfo(path);
            if (fi.Length > max + 1024) return null;
            byte[] data = File.ReadAllBytes(path);
            try { using (Image i = Load(data)) { } }
            catch (Exception) { return null; }
            return data;
        }

        public void Save(string root, string oldFolder)
        {
            string dir = Path.Combine(root, Slug(Name));
            bool same = oldFolder != null && string.Equals(Path.GetFullPath(oldFolder).TrimEnd('\\', '/'), Path.GetFullPath(dir).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
            if (!same && Directory.Exists(dir))
                throw new InvalidOperationException("A brand named " + Name + " already exists.");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "brand.json"), Json.Serialize(Json.Obj("name", Name.Trim(), "sender", Sender.Trim())), new UTF8Encoding(false));
            Write(Path.Combine(dir, "icon.png"), Icon);
            Write(Path.Combine(dir, "banner.jpg"), Banner);
            if (oldFolder != null && Directory.Exists(oldFolder) && !string.Equals(Path.GetFullPath(oldFolder).TrimEnd('\\', '/'), Path.GetFullPath(dir).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
                Remove(oldFolder);
            Folder = dir;
        }

        static void Write(string path, byte[] data)
        {
            if (data == null) { if (File.Exists(path)) File.Delete(path); }
            else File.WriteAllBytes(path, data);
        }

        public static void Remove(string dir)
        {
            foreach (string f in new string[] { "brand.json", "icon.png", "banner.jpg" })
            {
                string p = Path.Combine(dir, f);
                if (File.Exists(p)) File.Delete(p);
            }
            try { Directory.Delete(dir, false); } catch (Exception) { }
        }
    }
}
