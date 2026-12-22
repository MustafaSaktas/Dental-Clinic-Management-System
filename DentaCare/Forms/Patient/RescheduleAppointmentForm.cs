using DentaCare.Helpers;
using DentaCare.Models;

namespace DentaCare.Forms.Patient;

/// <summary>
/// Dialog allowing a patient to change the date/time slot and reason of an active appointment.
/// </summary>
public class RescheduleAppointmentForm : Form
{
    private readonly Appointment _appointment;
    private readonly ComboBox _cmbDentist;
    private readonly DateTimePicker _dtpDate;
    private readonly ComboBox _cmbSlot;
    private readonly TextBox _txtReason;
    private readonly Label _lblError;
    private List<Availability> _slots = [];

    public RescheduleAppointmentForm(Appointment appointment)
    {
        _appointment = appointment;

        Text = Language.Format("Reschedule Appointment #{0}", appointment.Id);
        ThemeManager.ApplyAppIcon(this);
        ClientSize = new Size(480, 465);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = ThemeManager.Surface;
        Font = ThemeManager.FontBody;

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 72,
            BackColor = ThemeManager.Sidebar
        };
        header.Controls.Add(new Label
        {
            Text = "Reschedule Appointment",
            Font = ThemeManager.FontTitle,
            ForeColor = Color.White,
            Location = new Point(24, 12),
            AutoSize = true
        });
        header.Controls.Add(new Label
        {
            Text = Language.Format("Current: {0}  •  {1}", appointment.TimeDisplay, appointment.DentistName),
            Font = ThemeManager.FontSmall,
            ForeColor = ColorTranslator.FromHtml("#BAE6FD"),
            Location = new Point(26, 44),
            AutoSize = true
        });

        int x = 28;
        int w = 424;
        int y = 90;

        Controls.Add(MakeLabel("Dentist", x, y));
        y += 22;
        _cmbDentist = new ComboBox
        {
            Location = new Point(x, y),
            Width = w,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 10F)
        };
        var dentists = AppServices.Dentists.GetAllDentists();
        int defaultIndex = 0;
        for (int i = 0; i < dentists.Count; i++)
        {
            _cmbDentist.Items.Add(dentists[i]);
            if (dentists[i].UserId == appointment.DentistId)
                defaultIndex = i;
        }
        if (_cmbDentist.Items.Count > 0)
            _cmbDentist.SelectedIndex = defaultIndex;
        _cmbDentist.SelectedIndexChanged += (_, _) => LoadAvailableSlots();
        y += 40;

        Controls.Add(MakeLabel("New Date", x, y));
        Controls.Add(MakeLabel("Available Time Slot", x + 204, y));
        y += 22;

        _dtpDate = new DateTimePicker
        {
            Location = new Point(x, y),
            Width = 186,
            Format = DateTimePickerFormat.Short,
            MinDate = DateTime.Today,
            Value = appointment.SlotStart.Date >= DateTime.Today ? appointment.SlotStart.Date : DateTime.Today.AddDays(1),
            Font = new Font("Segoe UI", 10F)
        };
        _dtpDate.ValueChanged += (_, _) => LoadAvailableSlots();

        _cmbSlot = new ComboBox
        {
            Location = new Point(x + 204, y),
            Width = w - 204,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 10F)
        };
        y += 42;

        Controls.Add(MakeLabel("Reason for Visit *", x, y));
        y += 22;
        _txtReason = new TextBox
        {
            Location = new Point(x, y),
            Size = new Size(w, 82),
            Multiline = true,
            Font = new Font("Segoe UI", 10F),
            BorderStyle = BorderStyle.FixedSingle,
            Text = appointment.Reason
        };
        y += 92;

        _lblError = new Label
        {
            Text = "",
            Font = ThemeManager.FontSmall,
            ForeColor = ThemeManager.Danger,
            Location = new Point(x, y),
            Size = new Size(w, 26)
        };
        y += 32;

        var lblNote = new Label
        {
            Text = "Note: Rescheduling resets status to Pending for dentist re-confirmation.",
            Font = ThemeManager.FontSmall,
            ForeColor = ThemeManager.TextMuted,
            Location = new Point(x, y),
            AutoSize = true
        };
        y += 28;

        var btnSave = ThemeManager.CreatePrimaryButton("Save Changes", 160, 38);
        btnSave.Location = new Point(x + w - 160, y);
        btnSave.Click += BtnSave_Click;

        var btnCancel = ThemeManager.CreateSecondaryButton("Cancel", 110, 38);
        btnCancel.Location = new Point(x + w - 282, y);
        btnCancel.Click += (_, _) => Close();

        AcceptButton = btnSave;
        CancelButton = btnCancel;

        Controls.AddRange([header, _cmbDentist, _dtpDate, _cmbSlot, _txtReason, _lblError, lblNote, btnCancel, btnSave]);
        Language.Apply(this);
        LoadAvailableSlots();
    }

    private static Label MakeLabel(string text, int x, int y) => new()
    {
        Text = text,
        Font = ThemeManager.FontBodyBold,
        ForeColor = ThemeManager.TextPrimary,
        Location = new Point(x, y),
        AutoSize = true
    };

    private void LoadAvailableSlots()
    {
        _cmbSlot.Items.Clear();
        _slots = [];
        Language.Set(_lblError, "");

        if (_cmbDentist.SelectedItem is not DentistProfile dentist) return;

        _slots = AppServices.Availability.GetAvailableSlots(dentist.UserId, _dtpDate.Value.Date).ToList();
        if (_slots.Count == 0)
        {
            _cmbSlot.Items.Add("No available slots");
            _cmbSlot.SelectedIndex = 0;
            _cmbSlot.Enabled = false;
            return;
        }

        _cmbSlot.Enabled = true;
        foreach (var s in _slots)
            _cmbSlot.Items.Add(s.TimeRangeDisplay);
        _cmbSlot.SelectedIndex = 0;
    }

    private void BtnSave_Click(object? sender, EventArgs e)
    {
        if (SessionManager.CurrentUser is null) return;

        if (!_cmbSlot.Enabled || _cmbSlot.SelectedIndex < 0 || _cmbSlot.SelectedIndex >= _slots.Count)
        {
            Language.Set(_lblError, "Please choose a date with an available time slot.");
            return;
        }
        if (string.IsNullOrWhiteSpace(_txtReason.Text))
        {
            Language.Set(_lblError, "Reason for visit cannot be empty.");
            return;
        }

        var newSlot = _slots[_cmbSlot.SelectedIndex];
        var result = AppServices.Appointments.RescheduleAppointment(
            _appointment.Id,
            SessionManager.CurrentUser.Id,
            newSlot.Id,
            _txtReason.Text);

        if (!result.Success)
        {
            LoadAvailableSlots();
            Language.Set(_lblError, result.Message);
            return;
        }

        DialogResult = DialogResult.OK;
        Close();
        NotificationHelper.ShowSuccess(Owner, result.Message, "Appointment Rescheduled");
    }
}
