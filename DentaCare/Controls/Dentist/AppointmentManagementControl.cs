using DentaCare.Helpers;
using DentaCare.Models;

namespace DentaCare.Controls.Dentist;

public class AppointmentManagementControl : UserControl
{
    private readonly ComboBox _cmbFilter;
    private readonly ComboBox _cmbDateFilter;
    private readonly DateTimePicker _dtpDate;
    private readonly TextBox _txtSearch;
    private readonly DataGridView _grid;
    private List<Appointment> _allRows = [];
    private List<Appointment> _rows = [];

    public AppointmentManagementControl()
    {
        BackColor = ThemeManager.Background;
        Font = ThemeManager.FontBody;

        var card = ThemeManager.CreateCard(new Padding(20));
        card.Dock = DockStyle.Fill;

        // Two-row toolbar prevents overlap at smaller window sizes (1024px minimum)
        var topBar = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 88,
            RowCount = 2,
            ColumnCount = 1,
            Padding = new Padding(0),
            Margin = new Padding(0)
        };
        topBar.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        topBar.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

        var filterFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 0),
            Margin = new Padding(0)
        };

        filterFlow.Controls.Add(new Label
        {
            Text = "Status:",
            Font = ThemeManager.FontBodyBold,
            ForeColor = ThemeManager.TextPrimary,
            AutoSize = true,
            Margin = new Padding(0, 6, 6, 0)
        });

        _cmbFilter = new ComboBox
        {
            Width = 128,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = ThemeManager.FontBody,
            Margin = new Padding(0, 1, 14, 0)
        };
        _cmbFilter.Items.Add("All");
        foreach (var s in Enum.GetValues<AppointmentStatus>())
            _cmbFilter.Items.Add(s.ToString());
        _cmbFilter.SelectedIndex = 0;
        _cmbFilter.SelectedIndexChanged += (_, _) => { if (!Language.FormattingItems) RefreshData(); };

        filterFlow.Controls.Add(_cmbFilter);

        filterFlow.Controls.Add(new Label
        {
            Text = "Date:",
            Font = ThemeManager.FontBodyBold,
            ForeColor = ThemeManager.TextPrimary,
            AutoSize = true,
            Margin = new Padding(0, 6, 6, 0)
        });

        _txtSearch = ThemeManager.CreateInputTextBox();
        _txtSearch.Width = 220;
        _txtSearch.PlaceholderText = "Search patient, phone, reason...";
        _txtSearch.Margin = new Padding(4, 1, 0, 0);
        _txtSearch.TextChanged += (_, _) => ApplyFilters();

        _dtpDate = new DateTimePicker
        {
            Width = 122,
            Format = DateTimePickerFormat.Short,
            Font = ThemeManager.FontBody,
            Visible = false,
            Margin = new Padding(0, 1, 12, 0)
        };
        _dtpDate.ValueChanged += (_, _) => ApplyFilters();

        _cmbDateFilter = new ComboBox
        {
            Width = 128,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = ThemeManager.FontBody,
            Margin = new Padding(0, 1, 8, 0)
        };
        _cmbDateFilter.Items.AddRange(["All Dates", "Today", "Upcoming", "Past", "Specific Date"]);
        _cmbDateFilter.SelectedIndex = 0;
        _cmbDateFilter.SelectedIndexChanged += (_, _) =>
        {
            if (Language.FormattingItems) return;
            _dtpDate.Visible = _cmbDateFilter.SelectedItem?.ToString() == "Specific Date";
            ApplyFilters();
        };

        filterFlow.Controls.Add(_cmbDateFilter);
        filterFlow.Controls.Add(_dtpDate);
        filterFlow.Controls.Add(_txtSearch);

        var actionBar = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0) };

        var btnRefresh = ThemeManager.CreateSecondaryButton("Refresh", 92, 34);
        btnRefresh.Location = new Point(0, 2);
        btnRefresh.Click += (_, _) => RefreshData();

        var actionFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            WrapContents = false,
            Padding = new Padding(0, 2, 0, 0)
        };

        var btnComplete = ThemeManager.CreatePrimaryButton("Complete", 104, 34);
        btnComplete.Margin = new Padding(8, 0, 0, 0);
        btnComplete.Click += (_, _) => RunAction("complete", (id, d) => AppServices.Appointments.CompleteAppointment(id, d));

        var btnReject = ThemeManager.CreateDangerButton("Reject", 88, 34);
        btnReject.Margin = new Padding(8, 0, 0, 0);
        btnReject.Click += (_, _) => RunAction("reject", (id, d) => AppServices.Appointments.RejectAppointment(id, d));

        var btnApprove = ThemeManager.CreateSuccessButton("Approve", 96, 34);
        btnApprove.Margin = new Padding(8, 0, 0, 0);
        btnApprove.Click += (_, _) => RunAction("approve", (id, d) => AppServices.Appointments.ApproveAppointment(id, d));

        actionFlow.Controls.AddRange([btnComplete, btnReject, btnApprove]);
        actionBar.Controls.Add(btnRefresh);
        actionBar.Controls.Add(actionFlow);

        topBar.Controls.Add(filterFlow, 0, 0);
        topBar.Controls.Add(actionBar, 0, 1);

        _grid = ThemeManager.CreateStyledGrid();
        _grid.Columns.Add("Id", "ID");
        _grid.Columns["Id"]!.FillWeight = 40;
        _grid.Columns.Add("TimeDisplay", "Date & Time");
        _grid.Columns["TimeDisplay"]!.FillWeight = 115;
        _grid.Columns.Add("PatientName", "Patient");
        _grid.Columns.Add("Phone", "Phone");
        _grid.Columns["Phone"]!.FillWeight = 85;
        _grid.Columns.Add("Reason", "Reason");
        _grid.Columns["Reason"]!.FillWeight = 135;
        _grid.Columns.Add("Status", "Status");
        _grid.Columns["Status"]!.FillWeight = 75;
        _grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.RowIndex < _rows.Count && _grid.Columns[e.ColumnIndex].Name == "Status")
                ThemeManager.StyleStatusCell(e, _rows[e.RowIndex].Status);
        };

        card.Controls.Add(_grid);
        card.Controls.Add(topBar);
        Controls.Add(card);
    }

    public void RefreshData()
    {
        if (SessionManager.CurrentUser is null) return;

        AppointmentStatus? filter = null;
        if (_cmbFilter.SelectedIndex > 0 && Enum.TryParse<AppointmentStatus>(_cmbFilter.SelectedItem?.ToString(), out var parsed))
            filter = parsed;

        _allRows = AppServices.Appointments.GetDentistAppointments(SessionManager.CurrentUser.Id, filter).ToList();
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        IEnumerable<Appointment> query = _allRows;

        string dateMode = _cmbDateFilter.SelectedItem?.ToString() ?? "All Dates";
        var today = DateTime.Today;
        query = dateMode switch
        {
            "Today" => query.Where(a => a.SlotStart.Date == today),
            "Upcoming" => query.Where(a => a.SlotStart.Date >= today),
            "Past" => query.Where(a => a.SlotStart.Date < today),
            "Specific Date" => query.Where(a => a.SlotStart.Date == _dtpDate.Value.Date),
            _ => query
        };

        string search = _txtSearch.Text.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(a =>
                a.PatientName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                a.PatientPhone.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                a.Reason.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                $"#{a.Id}".Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        _rows = query.ToList();
        _grid.Rows.Clear();
        foreach (var a in _rows)
            _grid.Rows.Add($"#{a.Id}", a.TimeDisplay, a.PatientName, a.PatientPhone, a.Reason, a.Status.ToString());
    }

    private void RunAction(string actionName, Func<int, int, ServiceResult> action)
    {
        if (SessionManager.CurrentUser is null) return;
        if (_grid.CurrentRow is null || _grid.CurrentRow.Index >= _rows.Count)
        {
            NotificationHelper.ShowInfo(this, $"Please select an appointment to {actionName}.");
            return;
        }

        var selected = _rows[_grid.CurrentRow.Index];
        var result = action(selected.Id, SessionManager.CurrentUser.Id);
        NotificationHelper.ShowResult(this, result.Success, result.Message, "Appointment Updated", "Action Not Allowed");
        RefreshData();
    }
}
