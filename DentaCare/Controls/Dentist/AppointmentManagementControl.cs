using DentaCare.Helpers;
using DentaCare.Models;

namespace DentaCare.Controls.Dentist;

public class AppointmentManagementControl : UserControl
{
    private readonly ComboBox _cmbFilter;
    private readonly DataGridView _grid;
    private List<Appointment> _rows = [];

    public AppointmentManagementControl()
    {
        BackColor = ThemeManager.Background;
        Font = ThemeManager.FontBody;

        var card = ThemeManager.CreateCard(new Padding(20));
        card.Dock = DockStyle.Fill;

        var topBar = new Panel { Dock = DockStyle.Top, Height = 52 };
        topBar.Controls.Add(new Label
        {
            Text = "Status:",
            Font = ThemeManager.FontBodyBold,
            ForeColor = ThemeManager.TextPrimary,
            Location = new Point(0, 10),
            AutoSize = true
        });

        _cmbFilter = new ComboBox
        {
            Location = new Point(56, 6),
            Width = 150,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = ThemeManager.FontBody
        };
        _cmbFilter.Items.Add("All");
        foreach (var s in Enum.GetValues<AppointmentStatus>())
            _cmbFilter.Items.Add(s.ToString());
        _cmbFilter.SelectedIndex = 0;
        _cmbFilter.SelectedIndexChanged += (_, _) => RefreshData();

        var actionFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 0)
        };

        var btnComplete = ThemeManager.CreatePrimaryButton("Complete", 110, 34);
        btnComplete.Margin = new Padding(8, 0, 0, 0);
        btnComplete.Click += (_, _) => RunAction("complete", (id, d) => AppServices.Appointments.CompleteAppointment(id, d));

        var btnReject = ThemeManager.CreateDangerButton("Reject", 96, 34);
        btnReject.Margin = new Padding(8, 0, 0, 0);
        btnReject.Click += (_, _) => RunAction("reject", (id, d) => AppServices.Appointments.RejectAppointment(id, d));

        var btnApprove = ThemeManager.CreateSuccessButton("Approve", 104, 34);
        btnApprove.Margin = new Padding(8, 0, 0, 0);
        btnApprove.Click += (_, _) => RunAction("approve", (id, d) => AppServices.Appointments.ApproveAppointment(id, d));

        actionFlow.Controls.AddRange([btnComplete, btnReject, btnApprove]);
        topBar.Controls.Add(_cmbFilter);
        topBar.Controls.Add(actionFlow);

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

        _rows = AppServices.Appointments.GetDentistAppointments(SessionManager.CurrentUser.Id, filter).ToList();
        _grid.Rows.Clear();
        foreach (var a in _rows)
            _grid.Rows.Add($"#{a.Id}", a.TimeDisplay, a.PatientName, a.PatientPhone, a.Reason, a.Status.ToString());
    }

    private void RunAction(string actionName, Func<int, int, ServiceResult> action)
    {
        if (SessionManager.CurrentUser is null) return;
        if (_grid.CurrentRow is null || _grid.CurrentRow.Index >= _rows.Count)
        {
            MessageBox.Show($"Please select an appointment to {actionName}.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var selected = _rows[_grid.CurrentRow.Index];
        var result = action(selected.Id, SessionManager.CurrentUser.Id);
        MessageBox.Show(result.Message, result.Success ? "Updated" : "Action Not Allowed",
            MessageBoxButtons.OK, result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        RefreshData();
    }
}
