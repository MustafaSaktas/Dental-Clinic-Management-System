using DentaCare.Controls.Shared;
using DentaCare.Helpers;
using DentaCare.Models;

namespace DentaCare.Controls.Dentist;

public class DentistDashboardControl : UserControl
{
    private readonly Label _lblToday;
    private readonly Label _lblPatients;
    private readonly Label _lblPending;
    private readonly Label _lblCompletedToday;
    private readonly BarChartControl _weeklyChart;
    private readonly DataGridView _gridToday;
    private List<Appointment> _rows = [];

    public DentistDashboardControl()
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

        // KPI Row
        var kpiRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 14)
        };
        for (int i = 0; i < 4; i++)
            kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

        kpiRow.Controls.Add(WrapMargin(ThemeManager.CreateKpiCard("Today's Appointments", out _lblToday, ThemeManager.Primary, "Scheduled for today")), 0, 0);
        kpiRow.Controls.Add(WrapMargin(ThemeManager.CreateKpiCard("Total Patients", out _lblPatients, ThemeManager.Sidebar, "Unique patients served")), 1, 0);
        kpiRow.Controls.Add(WrapMargin(ThemeManager.CreateKpiCard("Pending Requests", out _lblPending, ThemeManager.Warning, "Waiting for review")), 2, 0);
        kpiRow.Controls.Add(WrapMargin(ThemeManager.CreateKpiCard("Completed Today", out _lblCompletedToday, ThemeManager.Success, "Finished visits today"), true), 3, 0);

        // Bottom split: Chart + Today's appointments
        var bottomSplit = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        bottomSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
        bottomSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));

        _weeklyChart = new BarChartControl
        {
            Dock = DockStyle.Fill,
            ChartTitle = "Appointments (Last 7 Days)",
            LabelFormatter = Language.Weekday,
            BarColor = ThemeManager.Primary,
            Margin = new Padding(0, 0, 12, 0)
        };

        var todayCard = ThemeManager.CreateCard(new Padding(16));
        todayCard.Dock = DockStyle.Fill;
        todayCard.Margin = new Padding(6, 0, 0, 0);

        todayCard.Controls.Add(new Label
        {
            Text = "Today's Queue",
            Font = ThemeManager.FontHeading,
            ForeColor = ThemeManager.TextPrimary,
            Dock = DockStyle.Top,
            Height = 36
        });

        _gridToday = ThemeManager.CreateStyledGrid();
        _gridToday.Columns.Add("Time", "Time");
        _gridToday.Columns["Time"]!.FillWeight = 75;
        _gridToday.Columns.Add("Patient", "Patient");
        _gridToday.Columns.Add("Reason", "Reason");
        _gridToday.Columns["Reason"]!.FillWeight = 120;
        _gridToday.Columns.Add("Status", "Status");
        _gridToday.Columns["Status"]!.FillWeight = 75;
        _gridToday.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.RowIndex < _rows.Count && _gridToday.Columns[e.ColumnIndex].Name == "Status")
                ThemeManager.StyleStatusCell(e, _rows[e.RowIndex].Status);
        };

        todayCard.Controls.Add(_gridToday);
        _gridToday.BringToFront();

        bottomSplit.Controls.Add(_weeklyChart, 0, 0);
        bottomSplit.Controls.Add(todayCard, 1, 0);

        layout.Controls.Add(kpiRow, 0, 0);
        layout.Controls.Add(bottomSplit, 0, 1);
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

        var summary = AppServices.Reports.GetDentistDashboardSummary(dentistId);
        _lblToday.Text = summary.TodayAppointments.ToString();
        _lblPatients.Text = summary.TotalPatients.ToString();
        _lblPending.Text = summary.PendingRequests.ToString();
        _lblCompletedToday.Text = summary.CompletedToday.ToString();

        _weeklyChart.SetData(AppServices.Reports.GetWeeklyAppointmentStats(dentistId));

        _rows = AppServices.Appointments.GetDentistAppointments(dentistId)
            .Where(a => a.SlotStart.Date == DateTime.Today)
            .OrderBy(a => a.SlotStart)
            .ToList();

        _gridToday.Rows.Clear();
        foreach (var a in _rows)
            _gridToday.Rows.Add($"{a.SlotStart:HH:mm}-{a.SlotEnd:HH:mm}", a.PatientName, a.Reason, a.Status.ToString());
    }
}
