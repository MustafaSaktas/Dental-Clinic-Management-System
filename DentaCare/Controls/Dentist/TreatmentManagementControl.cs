using DentaCare.Helpers;
using DentaCare.Models;

namespace DentaCare.Controls.Dentist;

public class TreatmentManagementControl : UserControl
{
    private readonly ComboBox _cmbAppointment;
    private readonly TextBox _txtProcedure;
    private readonly TextBox _txtTooth;
    private readonly TextBox _txtNotes;
    private readonly DataGridView _grid;

    private List<Appointment> _completedAppointments = [];
    private List<Treatment> _treatments = [];

    public TreatmentManagementControl()
    {
        BackColor = ThemeManager.Background;
        Font = ThemeManager.FontBody;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 360));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // Left: Editor card
        var formCard = ThemeManager.CreateCard(new Padding(22));
        formCard.Dock = DockStyle.Fill;
        formCard.Margin = new Padding(0, 0, 12, 0);

        int y = 20;
        formCard.Controls.Add(new Label
        {
            Text = "Record / Edit Treatment",
            Font = ThemeManager.FontHeading,
            ForeColor = ThemeManager.TextPrimary,
            Location = new Point(22, y),
            AutoSize = true
        });
        y += 42;

        formCard.Controls.Add(new Label
        {
            Text = "Completed Appointment *",
            Font = ThemeManager.FontBodyBold,
            ForeColor = ThemeManager.TextPrimary,
            Location = new Point(22, y),
            AutoSize = true
        });
        y += 22;

        _cmbAppointment = new ComboBox
        {
            Location = new Point(22, y),
            Width = 310,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = ThemeManager.FontBody
        };
        _cmbAppointment.SelectedIndexChanged += (_, _) =>
        {
            if (!Language.FormattingItems) LoadExistingForSelectedAppointment();
        };
        formCard.Controls.Add(_cmbAppointment);
        y += 42;

        formCard.Controls.Add(new Label
        {
            Text = "Procedure Name *",
            Font = ThemeManager.FontBodyBold,
            ForeColor = ThemeManager.TextPrimary,
            Location = new Point(22, y),
            AutoSize = true
        });
        y += 22;
        _txtProcedure = ThemeManager.CreateInputTextBox();
        _txtProcedure.Location = new Point(22, y);
        _txtProcedure.Width = 310;
        _txtProcedure.PlaceholderText = "e.g., Composite Filling, Scaling";
        formCard.Controls.Add(_txtProcedure);
        y += 42;

        formCard.Controls.Add(new Label
        {
            Text = "Tooth Number / Area",
            Font = ThemeManager.FontBodyBold,
            ForeColor = ThemeManager.TextPrimary,
            Location = new Point(22, y),
            AutoSize = true
        });
        y += 22;
        _txtTooth = ThemeManager.CreateInputTextBox();
        _txtTooth.Location = new Point(22, y);
        _txtTooth.Width = 310;
        _txtTooth.PlaceholderText = "e.g., #14, #36, All";
        formCard.Controls.Add(_txtTooth);
        y += 42;

        formCard.Controls.Add(new Label
        {
            Text = "Clinical Notes",
            Font = ThemeManager.FontBodyBold,
            ForeColor = ThemeManager.TextPrimary,
            Location = new Point(22, y),
            AutoSize = true
        });
        y += 22;
        _txtNotes = new TextBox
        {
            Location = new Point(22, y),
            Size = new Size(310, 110),
            Multiline = true,
            Font = ThemeManager.FontBody,
            BorderStyle = BorderStyle.FixedSingle
        };
        formCard.Controls.Add(_txtNotes);
        y += 126;

        var btnSave = ThemeManager.CreatePrimaryButton("Save Treatment", 190, 38);
        btnSave.Location = new Point(22, y);
        btnSave.Click += BtnSave_Click;

        var btnClear = ThemeManager.CreateSecondaryButton("Clear", 108, 38);
        btnClear.Location = new Point(224, y);
        btnClear.Click += (_, _) =>
        {
            _txtProcedure.Clear();
            _txtTooth.Clear();
            _txtNotes.Clear();
        };

        formCard.Controls.AddRange([btnSave, btnClear]);

        // Right: Treatments table
        var listCard = ThemeManager.CreateCard(new Padding(18));
        listCard.Dock = DockStyle.Fill;

        var headerBar = new Panel { Dock = DockStyle.Top, Height = 44 };
        headerBar.Controls.Add(new Label
        {
            Text = "Recorded Treatments",
            Font = ThemeManager.FontHeading,
            ForeColor = ThemeManager.TextPrimary,
            Dock = DockStyle.Left,
            AutoSize = true,
            Padding = new Padding(0, 6, 0, 0)
        });

        var btnDelete = ThemeManager.CreateDangerButton("Delete Selected", 140, 34);
        btnDelete.Dock = DockStyle.Right;
        btnDelete.Click += BtnDelete_Click;
        headerBar.Controls.Add(btnDelete);

        _grid = ThemeManager.CreateStyledGrid();
        _grid.Columns.Add("Date", "Date");
        _grid.Columns["Date"]!.FillWeight = 75;
        _grid.Columns.Add("Patient", "Patient");
        _grid.Columns["Patient"]!.FillWeight = 95;
        _grid.Columns.Add("Procedure", "Procedure");
        _grid.Columns["Procedure"]!.FillWeight = 115;
        _grid.Columns.Add("Tooth", "Tooth #");
        _grid.Columns["Tooth"]!.FillWeight = 55;
        _grid.Columns["Tooth"]!.MinimumWidth = 82;
        _grid.Columns["Date"]!.MinimumWidth = 108;
        _grid.Columns.Add("Notes", "Notes");
        _grid.Columns["Notes"]!.FillWeight = 140;
        _grid.CellClick += (_, e) =>
        {
            if (e.RowIndex < 0 || e.RowIndex >= _treatments.Count) return;
            int targetApptId = _treatments[e.RowIndex].AppointmentId;
            int idx = _completedAppointments.FindIndex(a => a.Id == targetApptId);
            if (idx >= 0) _cmbAppointment.SelectedIndex = idx;
        };

        listCard.Controls.Add(_grid);
        listCard.Controls.Add(headerBar);

        layout.Controls.Add(formCard, 0, 0);
        layout.Controls.Add(listCard, 1, 0);
        Controls.Add(layout);
    }

    public void RefreshData()
    {
        if (SessionManager.CurrentUser is null) return;
        int dentistId = SessionManager.CurrentUser.Id;

        int? previousApptId = (_cmbAppointment.SelectedIndex >= 0 && _cmbAppointment.SelectedIndex < _completedAppointments.Count)
            ? _completedAppointments[_cmbAppointment.SelectedIndex].Id
            : null;

        _completedAppointments = AppServices.Appointments
            .GetDentistAppointments(dentistId, AppointmentStatus.Completed)
            .ToList();

        _cmbAppointment.Items.Clear();
        foreach (var a in _completedAppointments)
            _cmbAppointment.Items.Add($"#{a.Id} - {a.PatientName} ({a.SlotStart:dd MMM yyyy})");

        if (_cmbAppointment.Items.Count > 0)
        {
            int restoreIndex = previousApptId.HasValue
                ? _completedAppointments.FindIndex(a => a.Id == previousApptId.Value)
                : -1;
            _cmbAppointment.SelectedIndex = restoreIndex >= 0 ? restoreIndex : 0;
        }
        else
        {
            _txtProcedure.Clear();
            _txtTooth.Clear();
            _txtNotes.Clear();
        }

        _treatments = AppServices.Treatments.GetDentistTreatments(dentistId).ToList();
        _grid.Rows.Clear();
        foreach (var t in _treatments)
            _grid.Rows.Add(t.AppointmentDate.ToString("dd MMM yyyy"), t.PatientName, t.ProcedureName, t.ToothNumber, t.Notes);
    }

    private void LoadExistingForSelectedAppointment()
    {
        if (_cmbAppointment.SelectedIndex < 0 || _cmbAppointment.SelectedIndex >= _completedAppointments.Count) return;

        var appt = _completedAppointments[_cmbAppointment.SelectedIndex];
        _txtProcedure.Clear();
        _txtTooth.Clear();
        _txtNotes.Clear();
        var existing = AppServices.Treatments.GetTreatmentByAppointment(appt.Id);
        if (existing is not null)
        {
            _txtProcedure.Text = existing.ProcedureName;
            _txtTooth.Text = existing.ToothNumber;
            _txtNotes.Text = existing.Notes;
        }
    }

    private void BtnSave_Click(object? sender, EventArgs e)
    {
        if (SessionManager.CurrentUser is null) return;
        if (_cmbAppointment.SelectedIndex < 0 || _cmbAppointment.SelectedIndex >= _completedAppointments.Count)
        {
            NotificationHelper.ShowWarning(this, "Select a completed appointment first.", "Validation");
            return;
        }
        if (string.IsNullOrWhiteSpace(_txtProcedure.Text))
        {
            NotificationHelper.ShowWarning(this, "Procedure name is required.", "Validation");
            return;
        }

        var appt = _completedAppointments[_cmbAppointment.SelectedIndex];
        var res = AppServices.Treatments.SaveTreatment(
            SessionManager.CurrentUser.Id,
            appt.Id,
            _txtProcedure.Text,
            _txtTooth.Text,
            _txtNotes.Text);

        NotificationHelper.ShowResult(this, res.Success, res.Message, "Treatment Saved", "Error");
        if (res.Success) RefreshData();
    }

    private void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (SessionManager.CurrentUser is null) return;
        if (_grid.CurrentRow is null || _grid.CurrentRow.Index >= _treatments.Count)
        {
            NotificationHelper.ShowInfo(this, "Select a treatment record to delete.");
            return;
        }

        var t = _treatments[_grid.CurrentRow.Index];
        if (!NotificationHelper.Confirm(this, "Delete Treatment", Language.Format("Delete treatment \"{0}\" for {1}?", t.ProcedureName, t.PatientName), "Delete", isDanger: true)) return;

        var res = AppServices.Treatments.DeleteTreatment(t.Id, SessionManager.CurrentUser.Id);
        NotificationHelper.ShowResult(this, res.Success, res.Message, "Treatment Deleted", "Error");
        if (res.Success) RefreshData();
    }
}
