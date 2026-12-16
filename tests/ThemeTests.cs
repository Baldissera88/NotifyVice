namespace NotifyVice.Tests
{
    using System;

    public static class ThemeTests
    {
        public static void Run()
        {
            T.Equal("Vice", Palettes.Default, "Vice is the default");
            T.Equal("Vice", Palettes.SavedName(null), "nothing saved: Vice");
            T.Equal("Dark", Palettes.SavedName(" Dark "), "saved name is trimmed");
            T.Equal(7, Palettes.Choices.Length, "System and six themes");
            foreach (string n in Palettes.Choices)
            {
                if (n == "System") { T.Check(Palettes.Find(n) == null, "System has no palette"); continue; }
                Palette p = Palettes.Find(n.ToUpperInvariant());
                T.Check(p != null && p.Name == n, "palette " + n + " found without regard to case");
                Theme t = Theme.Named(n);
                T.Equal(n, t.Name, "Theme.Named(" + n + ")");
            }
            T.Check(Palettes.Find("Terminal").Corners == 0f && Palettes.Find("Terminal").MonoNumbers, "Terminal: square corners, mono numbers");
            T.Check(Palettes.Find("Amber").Corners == 0f && Palettes.Find("Amber").MonoNumbers, "Amber: square corners, mono numbers");
            T.Check(Palettes.Find("Synthwave").IsDark && Palettes.Find("Synthwave").Corners > 0f, "Synthwave is dark with rounded corners");
            T.Check(Palettes.Find("Nonsense") == null, "unknown name: no palette");
            T.Equal(6, Palettes.All().Count, "six palettes");

            // The migration runs once. An upgrade from 0.0.2 keeps System, a new install gets Vice written at once.
            Palettes.ThemeStart fresh = Palettes.Start(null, false, false);
            T.Check(fresh.Name == "Vice" && fresh.WriteTheme && fresh.WriteMarker, "migration: new install gets Vice, saved, marker set");
            Palettes.ThemeStart up = Palettes.Start("  ", false, true);
            T.Check(up.Name == "System" && up.WriteTheme && up.WriteMarker, "migration: upgrade without a theme gets System, saved");
            Palettes.ThemeStart chosen = Palettes.Start("Dark", false, true);
            T.Check(chosen.Name == "Dark" && !chosen.WriteTheme && chosen.WriteMarker, "migration: a saved theme stays, marker set");
            Palettes.ThemeStart later = Palettes.Start(null, true, true);
            T.Check(later.Name == "Vice" && later.WriteTheme && !later.WriteMarker, "migration: after the marker a missing theme is Vice, never System");
            T.Check(Palettes.Start("Light", true, false).Name == "Light" && !Palettes.Start("Light", true, false).WriteMarker, "migration: done stays done");
            // A second start of a new install: Bounds exists now, but the marker and the theme are saved.
            T.Equal("Vice", Palettes.Start("Vice", true, false).Name, "migration: second start of a new install stays Vice");

            // Reset of the theme writes the default instead of removing it.
            MemorySettingStore st = new MemorySettingStore();
            st.Set("Theme", "Dark");
            T.Equal(1, SettingsCatalog.Reset(SettingsCatalog.Appearance, st), "reset of the theme counts one value");
            T.Equal("Vice", st.Get("Theme"), "reset writes Vice instead of removing the theme");
            T.Equal(0, SettingsCatalog.Reset(SettingsCatalog.Appearance, st), "reset again changes nothing");
            T.Equal("Vice", st.Get("Theme"), "the theme stays Vice");

            // Every palette is complete and readable.
            foreach (Palette p in Palettes.All())
            {
                T.Check(Palettes.Contrast(p.Text, p.Bg) >= 4.5, p.Name + ": text on the page reaches 4.5:1");
                T.Check(Palettes.Contrast(p.Text, p.Card) >= 4.5, p.Name + ": text on a card reaches 4.5:1");
                T.Check(Palettes.Contrast(p.OnAccent, p.Accent) >= 4.5, p.Name + ": text on the accent reaches 4.5:1");
            }

            // The confirm window keeps its own three styles.
            T.Equal(Theme.Hex(0xFF4FB4).ToArgb(), ConfirmPalette.For("vice", false, Severity.Urgent).Severity.ToArgb(), "confirm palette: vice urgent");
        }
    }
}
