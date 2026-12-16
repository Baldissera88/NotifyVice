namespace NotifyVice
{
    using System.Drawing;

    // The colours of the confirm window. Keep in step with Get-Palette in DeviceScript.
    public sealed class ConfirmPalette
    {
        public Color Bg, Card, Border, Text, Text2, Text3, Severity, OnSeverity;

        public static ConfirmPalette For(string style, bool systemDark, Severity sev)
        {
            string s = (style ?? "system").ToLowerInvariant();
            if (s != "light" && s != "dark" && s != "vice") s = systemDark ? "dark" : "light";
            ConfirmPalette p = new ConfirmPalette();
            int[] c;
            if (s == "dark") c = new int[] { 0x191B20, 0x24272D, 0x363A42, 0xF5F7FA, 0xD3D7DE, 0xA2A8B2, 0x60CDFF, 0xFCE100, 0xFF99A4 };
            else if (s == "vice") c = new int[] { 0x120D26, 0x1C1535, 0x352A60, 0xFFF5FD, 0xE6D5F7, 0xB39CD6, 0x00EEFE, 0xFFB36B, 0xFF4FB4 };
            else c = new int[] { 0xEEF1F6, 0xFFFFFF, 0xD5DAE3, 0x111418, 0x454B54, 0x6E7580, 0x005FB8, 0x9D5D00, 0xC42B1C };
            p.Bg = Theme.Hex(c[0]);
            p.Card = Theme.Hex(c[1]);
            p.Border = Theme.Hex(c[2]);
            p.Text = Theme.Hex(c[3]);
            p.Text2 = Theme.Hex(c[4]);
            p.Text3 = Theme.Hex(c[5]);
            p.Severity = Theme.Hex(c[6 + (int)sev]);
            double lum = 0.299 * p.Severity.R + 0.587 * p.Severity.G + 0.114 * p.Severity.B;
            p.OnSeverity = lum > 150 ? Theme.Hex(0x111418) : Color.White;
            return p;
        }
    }
}
