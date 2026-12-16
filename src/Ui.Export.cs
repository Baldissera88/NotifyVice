namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Windows.Forms;

    // Copy for ticket and the exports of the Sent tab.
    public sealed partial class MainForm
    {
        // The devices to print or export: the ones selected when several are, else all of the message.
        List<Receipt> ReceiptsToUse(Sent s)
        {
            List<Receipt> pick = receipts.SelectedItems;
            if (pick != null && pick.Count > 1 && s.Receipts.Count > 0) return pick;
            return new List<Receipt>(s.Receipts);
        }

        string TenantLabelForText()
        {
            return tenant != null ? tenant.Label : "";
        }

        partial void CopyForTicket()
        {
            Sent s = messages.Current;
            if (s == null)
            {
                Status("Select a sent message to copy for a ticket.");
                return;
            }
            List<Receipt> rows = ReceiptsToUse(s);
            string text = TicketText.For(s, rows, TenantLabelForText(), AppInfo.Version);
            if (!Menus.Copy(text))
            {
                Status("The text could not be copied. Another program may be using the clipboard.");
                return;
            }
            Count("ticket_copy");
            int n = Math.Min(rows.Count, TicketText.MaxRows);
            Status("Copied for a ticket: " + Txt.Plural(n, "device", "devices") + ".");
        }

        partial void ExportResults(bool html)
        {
            Sent s = messages.Current;
            if (s == null)
            {
                Status("Select a sent message to export its results.");
                return;
            }
            if (!s.ReceiptsRead)
            {
                Status("The results of this message have not been read yet. Select Read results first.");
                return;
            }
            List<Receipt> rows = ReceiptsToUse(s);
            string ext = html ? "html" : "csv";
            string name = Exporter.FileName(s.Title, DateTime.Now, ext);
            string path = AskExportPath(html ? "Export results as HTML" : "Export results as CSV", name, html);
            if (path == null) return;
            string text = html ? Exporter.Html(s, rows, TenantLabelForText(), AppInfo.Version) : Exporter.Csv(s, rows);
            if (!SaveExport(path, text, html)) return;
            Count(html ? "export_html" : "export_csv");
            Status("Exported " + Txt.Plural(Math.Min(rows.Count, Exporter.MaxRows), "device", "devices") + " to " + path + ".");
        }

        partial void ExportSentList()
        {
            List<Sent> list = new List<Sent>(messages.Rows);
            if (list.Count == 0)
            {
                Status("There are no sent messages to export.");
                return;
            }
            string name = Exporter.FileName("sent-messages", DateTime.Now, "csv");
            string path = AskExportPath("Export the list of sent messages as CSV", name, false);
            if (path == null) return;
            if (!SaveExport(path, Exporter.SentListCsv(list), false)) return;
            Count("export_list");
            Status("Exported " + Txt.Plural(Math.Min(list.Count, Exporter.MaxRows), "message", "messages") + " to " + path + ".");
        }

        string AskExportPath(string caption, string fileName, bool html)
        {
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Title = caption;
                d.FileName = fileName;
                d.DefaultExt = html ? "html" : "csv";
                d.AddExtension = true;
                d.Filter = html ? "HTML file (*.html)|*.html|All files (*.*)|*.*" : "CSV file (*.csv)|*.csv|All files (*.*)|*.*";
                d.OverwritePrompt = true;
                return d.ShowDialog(this) == DialogResult.OK ? d.FileName : null;
            }
        }

        bool SaveExport(string path, string text, bool html)
        {
            try
            {
                Exporter.Save(path, text, html);
                return true;
            }
            catch (Exception ex)
            {
                Status("The file could not be saved: " + ex.Message);
                return false;
            }
        }
    }
}
