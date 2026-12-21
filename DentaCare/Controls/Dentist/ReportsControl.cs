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
            RowCount = 2,
            ColumnCount = 1
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 128));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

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

        layout.Controls.Add(kpiRow, 0, 0);
        layout.Controls.Add(chartsRow, 0, 1);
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
}
