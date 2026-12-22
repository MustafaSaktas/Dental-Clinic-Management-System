using DentaCare.Forms.Patient;
using DentaCare.Helpers;
using DentaCare.Models;

namespace DentaCare.Controls.Patient;

public class MyAppointmentsControl : UserControl
{
    private readonly ComboBox _cmbFilter;
    private readonly TextBox _txtSearch;
    private readonly DataGridView _grid;
    private List<Appointment> _allRows = [];
    private List<Appointment> _rows = [];

    public MyAppointmentsControl()
    {
        BackColor = ThemeManager.Background;
        Font = ThemeManager.FontBody;

        var card = ThemeManager.CreateCard(new Padding(20));
        card.Dock = DockStyle.Fill;

        var topBar = new Panel { Dock = DockStyle.Top, Height = 52 };

        var filterFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 0)
        };

        filterFlow.Controls.Add(new Label
        {
            Text = "Status:",
            Font = ThemeManager.FontBodyBold,
            ForeColor = ThemeManager.TextPrimary,
            AutoSize = true,
            Margin = new Padding(0, 7, 6, 0)
        });

        _cmbFilter = new ComboBox
        {
            Width = 118,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = ThemeManager.FontBody,
            Margin = new Padding(0, 2, 10, 0)
        };
        _cmbFilter.Items.Add("All");
        foreach (var status in Enum.GetValues<AppointmentStatus>())
            _cmbFilter.Items.Add(status.ToString());
        _cmbFilter.SelectedIndex = 0;
        _cmbFilter.SelectedIndexChanged += (_, _) => { if (!Language.FormattingItems) RefreshData(); };

        _txtSearch = ThemeManager.CreateInputTextBox();
        _txtSearch.Width = 180;
        _txtSearch.PlaceholderText = "Search dentist, reason...";
        _txtSearch.Margin = new Padding(0, 2, 0, 0);
        _txtSearch.TextChanged += (_, _) => ApplyFilters();

        filterFlow.Controls.Add(_cmbFilter);
        filterFlow.Controls.Add(_txtSearch);

        var actionFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 0)
        };

        var btnCancel = ThemeManager.CreateDangerButton("Cancel Selected", 122, 34);
        btnCancel.Margin = new Padding(6, 0, 0, 0);
        btnCancel.Click += BtnCancel_Click;

        var btnReschedule = ThemeManager.CreatePrimaryButton("Reschedule", 104, 34);
        btnReschedule.Margin = new Padding(6, 0, 0, 0);
        btnReschedule.Click += BtnReschedule_Click;

        var btnRefresh = ThemeManager.CreateSecondaryButton("Refresh", 80, 34);
        btnRefresh.Margin = new Padding(6, 0, 0, 0);
        btnRefresh.Click += (_, _) => RefreshData();

        actionFlow.Controls.AddRange([btnCancel, btnReschedule, btnRefresh]);
        topBar.Controls.Add(filterFlow);
        topBar.Controls.Add(actionFlow);

        _grid = ThemeManager.CreateStyledGrid();
        _grid.Columns.Add("Id", "ID");
        _grid.Columns["Id"]!.FillWeight = 40;
        _grid.Columns.Add("TimeDisplay", "Date & Time");
        _grid.Columns["TimeDisplay"]!.FillWeight = 115;
        _grid.Columns.Add("DentistName", "Dentist");
        _grid.Columns.Add("Room", "Room");
        _grid.Columns["Room"]!.FillWeight = 50;
        _grid.Columns.Add("Reason", "Reason");
        _grid.Columns["Reason"]!.FillWeight = 140;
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

        _allRows = AppServices.Appointments.GetPatientAppointments(SessionManager.CurrentUser.Id, filter).ToList();
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        string query = _txtSearch.Text.Trim();
        _rows = string.IsNullOrEmpty(query)
            ? _allRows
            : _allRows.Where(a =>
                a.DentistName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                a.Reason.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                a.Room.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                $"#{a.Id}".Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();

        _grid.Rows.Clear();
        foreach (var a in _rows)
            _grid.Rows.Add($"#{a.Id}", a.TimeDisplay, a.DentistName, a.Room, a.Reason, a.Status.ToString());
    }

    private void BtnReschedule_Click(object? sender, EventArgs e)
    {
        if (SessionManager.CurrentUser is null) return;
        if (_grid.CurrentRow is null || _grid.CurrentRow.Index >= _rows.Count)
        {
            NotificationHelper.ShowInfo(this, "Please select an appointment to reschedule.");
            return;
        }

        var selected = _rows[_grid.CurrentRow.Index];
        if (selected.Status is not (AppointmentStatus.Pending or AppointmentStatus.Confirmed))
        {
            NotificationHelper.ShowWarning(this, "Only Pending or Confirmed appointments can be rescheduled.", "Cannot Reschedule");
            return;
        }

        using var dialog = new RescheduleAppointmentForm(selected);
        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
            RefreshData();
    }

    private void BtnCancel_Click(object? sender, EventArgs e)
    {
        if (SessionManager.CurrentUser is null) return;
        if (_grid.CurrentRow is null || _grid.CurrentRow.Index >= _rows.Count)
        {
            NotificationHelper.ShowInfo(this, "Please select an appointment first.");
            return;
        }

        var selected = _rows[_grid.CurrentRow.Index];
        if (selected.Status is not (AppointmentStatus.Pending or AppointmentStatus.Confirmed))
        {
            NotificationHelper.ShowWarning(this, "Only Pending or Confirmed appointments can be cancelled.", "Cannot Cancel");
            return;
        }

        if (!NotificationHelper.Confirm(
            this,
            "Cancel Appointment",
            Language.Format("Cancel your appointment with {0} on {1}?", selected.DentistName, selected.TimeDisplay),
            "Cancel Visit",
            isDanger: true)) return;

        var result = AppServices.Appointments.CancelAppointment(selected.Id, SessionManager.CurrentUser.Id);
        NotificationHelper.ShowResult(this, result.Success, result.Message, "Appointment Cancelled", "Error");
        RefreshData();
    }
}
