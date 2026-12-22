using System.Globalization;
using System.Text;
using DentaCare.Controls.Shared;
using DentaCare.Helpers;

namespace DentaCare.Controls.Dentist;

public class ReportsControl : UserControl
{
    private readonly Label _lblTotalAppts;
    private readonly Label _lblTotalTreatments;
    private readonly Label _lblCompletionRate;
    private readonly BarChartControl _statusChart;
    private readonly BarChartControl _treatmentChart;

    public ReportsControl()
    {
        BackColor = ThemeManager.Background;
        Font = ThemeManager.FontBody;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 128));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Top action bar with Export button
        var actionBar = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 6) };
        actionBar.Controls.Add(new Label
        {
            Text = "Clinic Statistics & Summary",
            Font = ThemeManager.FontHeading,
            ForeColor = ThemeManager.TextPrimary,
            Dock = DockStyle.Left,
            AutoSize = true,
            Padding = new Padding(0, 8, 0, 0)
        });

        var btnExportCsv = ThemeManager.CreatePrimaryButton("Export CSV (Excel)", 170, 36);
        btnExportCsv.Dock = DockStyle.Right;
        btnExportCsv.Click += BtnExportCsv_Click;
        actionBar.Controls.Add(btnExportCsv);

        var kpiRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 14)
        };
        for (int i = 0; i < 3; i++)
            kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));

        kpiRow.Controls.Add(WrapMargin(ThemeManager.CreateKpiCard("Total Appointments", out _lblTotalAppts, ThemeManager.Primary, "All recorded statuses")), 0, 0);
        kpiRow.Controls.Add(WrapMargin(ThemeManager.CreateKpiCard("Total Treatments", out _lblTotalTreatments, ThemeManager.Sidebar, "Completed clinical records")), 1, 0);
        kpiRow.Controls.Add(WrapMargin(ThemeManager.CreateKpiCard("Completion Rate", out _lblCompletionRate, ThemeManager.Success, "Completed vs total"), true), 2, 0);

        var chartsRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        chartsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        chartsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        _statusChart = new BarChartControl
        {
            Dock = DockStyle.Fill,
            ChartTitle = "Appointments by Status",
            LabelFormatter = Language.Text,
            BarColor = ThemeManager.Primary,
            Margin = new Padding(0, 0, 10, 0)
        };

        _treatmentChart = new BarChartControl
        {
            Dock = DockStyle.Fill,
            ChartTitle = "Treatments by Procedure",
            BarColor = ThemeManager.Sidebar,
            Margin = new Padding(10, 0, 0, 0)
        };

        chartsRow.Controls.Add(_statusChart, 0, 0);
        chartsRow.Controls.Add(_treatmentChart, 1, 0);

        layout.Controls.Add(actionBar, 0, 0);
        layout.Controls.Add(kpiRow, 0, 1);
        layout.Controls.Add(chartsRow, 0, 2);
        Controls.Add(layout);
    }

    private static Panel WrapMargin(Panel card, bool isLast = false)
    {
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, isLast ? 0 : 12, 0);
        return card;
    }

    public void RefreshData()
    {
        if (SessionManager.CurrentUser is null) return;
        int dentistId = SessionManager.CurrentUser.Id;

        var statusStats = AppServices.Reports.GetStatusBreakdown(dentistId);
        var treatmentStats = AppServices.Reports.GetTreatmentBreakdown(dentistId);

        int totalAppts = statusStats.Sum(s => s.Value);
        int completed = statusStats.FirstOrDefault(s => s.Label == "Completed")?.Value ?? 0;
        int totalTreatments = treatmentStats.Sum(t => t.Value);
        double rate = totalAppts == 0 ? 0 : (completed * 100.0) / totalAppts;

        _lblTotalAppts.Text = totalAppts.ToString();
        _lblTotalTreatments.Text = totalTreatments.ToString();
        _lblCompletionRate.Text = $"{rate:0}%";

        _statusChart.SetData(statusStats);
        _treatmentChart.SetData(treatmentStats);
    }

    private void BtnExportCsv_Click(object? sender, EventArgs e)
    {
        try
        {
            if (SessionManager.CurrentUser is null) return;
            int dentistId = SessionManager.CurrentUser.Id;

            using var sfd = new SaveFileDialog
            {
                Title = Language.Text("Export Report to CSV"),
                Filter = Language.Text("CSV Files (*.csv)|*.csv"),
                FileName = $"DentaCare_Report_{DateTime.Now:yyyy-MM-dd}.csv"
            };

            if (sfd.ShowDialog(FindForm()) != DialogResult.OK) return;

            var statusStats = AppServices.Reports.GetStatusBreakdown(dentistId);
            var treatmentStats = AppServices.Reports.GetTreatmentBreakdown(dentistId);
            var appointments = AppServices.Appointments.GetDentistAppointments(dentistId);

            int totalAppts = statusStats.Sum(s => s.Value);
            int completed = statusStats.FirstOrDefault(s => s.Label == "Completed")?.Value ?? 0;
            int totalTreatments = treatmentStats.Sum(t => t.Value);
            double rate = totalAppts == 0 ? 0 : (completed * 100.0) / totalAppts;

            var sb = new StringBuilder();
            sb.AppendLine("DentaCare Clinic Report");
            sb.AppendLine(CsvRow("Dentist", SessionManager.CurrentUser.FullName));
            sb.AppendLine(CsvRow("Generated At", DateTime.Now.ToString("yyyy-MM-dd HH:mm")));
            sb.AppendLine();

            sb.AppendLine("SUMMARY");
            sb.AppendLine(CsvRow("Metric", "Value"));
            sb.AppendLine(CsvRow("Total Appointments", totalAppts.ToString()));
            sb.AppendLine(CsvRow("Total Treatments", totalTreatments.ToString()));
            sb.AppendLine(CsvRow("Completion Rate", $"{rate:0}%"));
            sb.AppendLine();

            sb.AppendLine("APPOINTMENTS BY STATUS");
            sb.AppendLine(CsvRow("Status", "Count"));
            foreach (var s in statusStats)
                sb.AppendLine(CsvRow(s.Label, s.Value.ToString()));
            sb.AppendLine();

            sb.AppendLine("TREATMENTS BY PROCEDURE");
            sb.AppendLine(CsvRow("Procedure", "Count"));
            foreach (var t in treatmentStats)
                sb.AppendLine(CsvRow(t.Label, t.Value.ToString()));
            sb.AppendLine();

            sb.AppendLine("APPOINTMENT DETAILS");
            sb.AppendLine(CsvRow("ID", "Date & Time", "Patient", "Phone", "Reason", "Status"));
            foreach (var a in appointments)
            {
                // A text prefix avoids Excel dropping leading zeros without using a formula.
                string phone = a.PatientPhone?.Trim() ?? "";
                if (phone.StartsWith('0')) phone = "'" + phone;
                sb.AppendLine(CsvRow(a.Id.ToString(), a.TimeDisplay, a.PatientName, phone, a.Reason, a.Status.ToString()));
            }

            // UTF-8 with BOM so Microsoft Excel renders Turkish/special characters properly
            File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            NotificationHelper.ShowSuccess(this, Language.Format("Report exported to {0}", Path.GetFileName(sfd.FileName)), "Export Complete");
        }
        catch (Exception)
        {
            NotificationHelper.ShowError(this, "Check database access and the selected folder.", "Export Failed");
        }
    }

    private static string CsvRow(params string[] fields)
    {
        string separator = CultureInfo.CurrentCulture.TextInfo.ListSeparator;
        return string.Join(separator, fields.Select(value => EscapeCsv(value, separator)));
    }

    private static string EscapeCsv(string value, string separator)
    {
        if (string.IsNullOrEmpty(value)) return "";
        // CSV quoting alone does not prevent Excel from evaluating formulas.
        string trimmed = value.TrimStart();
        if (trimmed.Length > 0 && trimmed[0] is '=' or '+' or '-' or '@')
            value = "'" + value;
        if (value.Contains(separator) || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}
