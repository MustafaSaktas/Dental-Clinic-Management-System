using DentaCare.Helpers;
using DentaCare.Models;

namespace DentaCare.Controls.Patient;

public class PatientDashboardControl : UserControl
{
    private readonly Label _lblUpcoming;
    private readonly Label _lblPending;
    private readonly Label _lblCompleted;
    private readonly Label _lblTreatments;
    private readonly Label _lblNextDetails;
    private readonly DataGridView _gridRecent;
    private List<Appointment> _rows = [];

    public PatientDashboardControl(Action onBookClick, Action onViewAllClick)
    {
        BackColor = ThemeManager.Background;
        Font = ThemeManager.FontBody;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1,
            BackColor = ThemeManager.Background
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 128));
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

        kpiRow.Controls.Add(WrapMargin(ThemeManager.CreateKpiCard("Upcoming Visits", out _lblUpcoming, ThemeManager.Primary, "Pending & Confirmed")), 0, 0);
        kpiRow.Controls.Add(WrapMargin(ThemeManager.CreateKpiCard("Pending Requests", out _lblPending, ThemeManager.Warning, "Awaiting dentist approval")), 1, 0);
        kpiRow.Controls.Add(WrapMargin(ThemeManager.CreateKpiCard("Completed Visits", out _lblCompleted, ThemeManager.Success, "Total finished visits")), 2, 0);
        kpiRow.Controls.Add(WrapMargin(ThemeManager.CreateKpiCard("Treatment Records", out _lblTreatments, ThemeManager.Sidebar, "Recorded procedures"), true), 3, 0);

        // Next appointment highlight card
        var nextCard = ThemeManager.CreateCard(new Padding(20));
        nextCard.Dock = DockStyle.Fill;
        nextCard.Margin = new Padding(0, 0, 0, 14);

        var nextTextPanel = new Panel { Dock = DockStyle.Fill };
        var lblNextTitle = new Label
        {
            Text = "Next Scheduled Appointment",
            Font = ThemeManager.FontHeading,
            ForeColor = ThemeManager.TextPrimary,
            Dock = DockStyle.Top,
            Height = 30
        };

        _lblNextDetails = new Label
        {
            Text = "You have no upcoming appointments.",
            Font = new Font("Segoe UI", 10.5F),
            ForeColor = ThemeManager.TextMuted,
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 4, 16, 0)
        };
        nextTextPanel.Controls.Add(_lblNextDetails);
        nextTextPanel.Controls.Add(lblNextTitle);

        var nextButtonPanel = new Panel { Dock = DockStyle.Right, Width = 196 };
        var btnQuickBook = ThemeManager.CreatePrimaryButton("+ Book Appointment", 180, 40);
        btnQuickBook.Location = new Point(12, 16);
        btnQuickBook.Click += (_, _) => onBookClick();
        nextButtonPanel.Controls.Add(btnQuickBook);

        nextCard.Controls.Add(nextTextPanel);
        nextCard.Controls.Add(nextButtonPanel);

        // Recent appointments card
        var recentCard = ThemeManager.CreateCard(new Padding(16));
        recentCard.Dock = DockStyle.Fill;

        var headerPanel = new Panel { Dock = DockStyle.Top, Height = 40 };
        headerPanel.Controls.Add(new Label
        {
            Text = "Recent Appointments",
            Font = ThemeManager.FontHeading,
            ForeColor = ThemeManager.TextPrimary,
            Dock = DockStyle.Left,
            AutoSize = true,
            Padding = new Padding(0, 6, 0, 0)
        });

        var btnViewAll = ThemeManager.CreateSecondaryButton("View All", 110, 32);
        btnViewAll.Dock = DockStyle.Right;
        btnViewAll.Click += (_, _) => onViewAllClick();
        headerPanel.Controls.Add(btnViewAll);

        _gridRecent = ThemeManager.CreateStyledGrid();
        _gridRecent.Columns.Add("TimeDisplay", "Date & Time");
        _gridRecent.Columns.Add("DentistName", "Dentist");
        _gridRecent.Columns.Add("Reason", "Reason");
        _gridRecent.Columns.Add("Status", "Status");
        _gridRecent.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.RowIndex < _rows.Count && _gridRecent.Columns[e.ColumnIndex].Name == "Status")
                ThemeManager.StyleStatusCell(e, _rows[e.RowIndex].Status);
        };

        recentCard.Controls.Add(_gridRecent);
        recentCard.Controls.Add(headerPanel);

        layout.Controls.Add(kpiRow, 0, 0);
        layout.Controls.Add(nextCard, 0, 1);
        layout.Controls.Add(recentCard, 0, 2);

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
        int patientId = SessionManager.CurrentUser.Id;

        var summary = AppServices.Reports.GetPatientDashboardSummary(patientId);
        _lblUpcoming.Text = summary.UpcomingCount.ToString();
        _lblPending.Text = summary.PendingCount.ToString();
        _lblCompleted.Text = summary.CompletedCount.ToString();
        _lblTreatments.Text = summary.TotalTreatments.ToString();

        if (summary.NextAppointment is { } next)
        {
            _lblNextDetails.ForeColor = ThemeManager.TextPrimary;
            Language.Bind(_lblNextDetails, () =>
                next.SlotStart.ToString("dddd, dd MMM yyyy  HH:mm", Language.Culture) +
                $" - {next.SlotEnd:HH:mm}   •   {next.DentistName} " +
                $"({Language.Specialty(next.DentistSpecialty, next.Room)})\n" +
                Language.Format("Reason: {0}   •   Status: {1}", next.Reason, Language.Text(next.Status.ToString())));
        }
        else
        {
            _lblNextDetails.ForeColor = ThemeManager.TextMuted;
            Language.Set(_lblNextDetails, "You have no upcoming appointments. Click \"+ Book Appointment\" to schedule a visit.");
        }

        _rows = AppServices.Appointments.GetPatientAppointments(patientId).Take(6).ToList();
        _gridRecent.Rows.Clear();
        foreach (var a in _rows)
            _gridRecent.Rows.Add(a.TimeDisplay, a.DentistName, a.Reason, a.Status.ToString());
    }
}
