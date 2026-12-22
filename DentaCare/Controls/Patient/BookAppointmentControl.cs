using DentaCare.Helpers;
using DentaCare.Models;

namespace DentaCare.Controls.Patient;

public class BookAppointmentControl : UserControl
{
    private readonly ComboBox _cmbDentist;
    private readonly DateTimePicker _dtpDate;
    private readonly FlowLayoutPanel _slotFlow;
    private readonly Label _lblSelectedSlot;
    private readonly TextBox _txtReason;
    private readonly Label _lblMessage;
    private readonly Action _onBooked;

    private Availability? _selectedSlot;
    private readonly List<Button> _slotButtons = [];
    private bool _suppressEvents;

    public BookAppointmentControl(Action onBooked)
    {
        _onBooked = onBooked;
        BackColor = ThemeManager.Background;
        Font = ThemeManager.FontBody;

        var card = ThemeManager.CreateCard(new Padding(28));
        card.Dock = DockStyle.Fill;

        var lblHeader = new Label
        {
            Text = "Schedule a New Dental Appointment",
            Font = ThemeManager.FontHeading,
            ForeColor = ThemeManager.TextPrimary,
            Location = new Point(28, 22),
            AutoSize = true
        };

        var lblHint = new Label
        {
            Text = "Select a dentist, choose a date, pick an available time slot, and describe your visit.",
            Font = ThemeManager.FontBody,
            ForeColor = ThemeManager.TextMuted,
            Location = new Point(28, 50),
            AutoSize = true
        };

        // Dentist picker
        var lblDentist = new Label
        {
            Text = "Dentist",
            Font = ThemeManager.FontBodyBold,
            ForeColor = ThemeManager.TextPrimary,
            Location = new Point(28, 96),
            AutoSize = true
        };

        _cmbDentist = new ComboBox
        {
            Location = new Point(28, 120),
            Width = 360,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 10F)
        };
        _cmbDentist.SelectedIndexChanged += (_, _) => { if (!_suppressEvents && !Language.FormattingItems) LoadSlots(); };

        // Date picker
        var lblDate = new Label
        {
            Text = "Preferred Date",
            Font = ThemeManager.FontBodyBold,
            ForeColor = ThemeManager.TextPrimary,
            Location = new Point(418, 96),
            AutoSize = true
        };

        _dtpDate = new DateTimePicker
        {
            Location = new Point(418, 120),
            Width = 220,
            Format = DateTimePickerFormat.Short,
            MinDate = DateTime.Today,
            Font = new Font("Segoe UI", 10F)
        };
        _dtpDate.ValueChanged += (_, _) => { if (!_suppressEvents && !Language.FormattingItems) LoadSlots(); };

        // Available slots section
        var lblSlotsTitle = new Label
        {
            Text = "Time Slots",
            Font = ThemeManager.FontBodyBold,
            ForeColor = ThemeManager.TextPrimary,
            Location = new Point(28, 174),
            AutoSize = true
        };

        var availableKey = new Label
        {
            Text = "□ Available",
            Font = ThemeManager.FontBodyBold,
            ForeColor = ThemeManager.Primary,
            Location = new Point(150, 174),
            AutoSize = true
        };
        var bookedKey = new Label
        {
            Text = "╱ Booked",
            Font = ThemeManager.FontBodyBold,
            ForeColor = ThemeManager.Danger,
            Location = new Point(272, 174),
            AutoSize = true
        };

        _slotFlow = new FlowLayoutPanel
        {
            Location = new Point(28, 200),
            Size = new Size(760, 120),
            AutoScroll = true,
            BackColor = ThemeManager.Background,
            Padding = new Padding(10)
        };
        ThemeManager.ApplyPanelBorder(_slotFlow);

        _lblSelectedSlot = new Label
        {
            Text = "Selected Slot: None",
            Font = ThemeManager.FontBodyBold,
            ForeColor = ThemeManager.Primary,
            Location = new Point(28, 330),
            AutoSize = true
        };

        // Reason input
        var lblReason = new Label
        {
            Text = "Reason for Visit / Notes *",
            Font = ThemeManager.FontBodyBold,
            ForeColor = ThemeManager.TextPrimary,
            Location = new Point(28, 368),
            AutoSize = true
        };

        var reasonFrame = new Panel
        {
            Location = new Point(28, 392),
            Size = new Size(760, 86),
            Padding = new Padding(2),
            BackColor = ThemeManager.TextMuted
        };
        _txtReason = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            Font = new Font("Segoe UI", 10F),
            BorderStyle = BorderStyle.None,
            PlaceholderText = "e.g., Routine check-up, tooth pain, cleaning, braces consultation..."
        };
        reasonFrame.Controls.Add(_txtReason);
        _txtReason.Enter += (_, _) => reasonFrame.BackColor = ThemeManager.Primary;
        _txtReason.Leave += (_, _) => reasonFrame.BackColor = ThemeManager.TextMuted;

        card.Resize += (_, _) =>
        {
            int innerWidth = Math.Max(300, card.ClientSize.Width - 56);
            _slotFlow.Width = innerWidth;
            reasonFrame.Width = innerWidth;
        };

        _lblMessage = new Label
        {
            Location = new Point(28, 490),
            Size = new Size(520, 26),
            Font = ThemeManager.FontBody
        };

        var btnSubmit = ThemeManager.CreatePrimaryButton("Confirm Booking Request", 220, 42);
        btnSubmit.Location = new Point(28, 524);
        btnSubmit.Click += BtnSubmit_Click;

        card.Controls.AddRange([
            lblHeader, lblHint,
            lblDentist, _cmbDentist,
            lblDate, _dtpDate,
            lblSlotsTitle, availableKey, bookedKey, _slotFlow, _lblSelectedSlot,
            lblReason, reasonFrame,
            _lblMessage, btnSubmit
        ]);

        Controls.Add(card);
    }

    public void RefreshData()
    {
        _suppressEvents = true;
        try
        {
            Language.Set(_lblMessage, "");
            _cmbDentist.Items.Clear();
            var dentists = AppServices.Dentists.GetAllDentists();
            foreach (var d in dentists)
                _cmbDentist.Items.Add(d);

            if (_cmbDentist.Items.Count > 0)
                _cmbDentist.SelectedIndex = 0;
            else
                ShowMessage("No dentists are available yet. Please contact the clinic.", isError: false);

            _dtpDate.Value = DateTime.Today.AddDays(1);
        }
        finally
        {
            _suppressEvents = false;
        }
        LoadSlots();
    }

    private void LoadSlots()
    {
        _selectedSlot = null;
        Language.Set(_lblSelectedSlot, "Selected Slot: None");
        _slotButtons.Clear();
        while (_slotFlow.Controls.Count > 0)
            _slotFlow.Controls[0].Dispose();

        if (_cmbDentist.SelectedItem is not DentistProfile dentist) return;

        var now = DateTime.Now;
        var slots = AppServices.Availability.GetSlotsForDentist(dentist.UserId, _dtpDate.Value.Date)
            .Where(slot => slot.SlotStart > now)
            .OrderBy(slot => slot.SlotStart)
            .ToList();
        if (slots.Count == 0)
        {
            _slotFlow.Controls.Add(new Label
            {
                Text = "No available slots for this dentist on the selected date. Try another day.",
                Font = ThemeManager.FontBody,
                ForeColor = ThemeManager.TextMuted,
                AutoSize = true,
                Padding = new Padding(8, 12, 8, 8)
            });
            Language.Apply(_slotFlow);
            return;
        }

        foreach (var slot in slots)
        {
            var btn = new Button
            {
                Text = slot.TimeRangeDisplay,
                Width = 132,
                Height = 40,
                Margin = new Padding(6),
                BackColor = ThemeManager.Surface,
                ForeColor = ThemeManager.TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Font = ThemeManager.FontBodyBold,
                Cursor = Cursors.Hand,
                Tag = slot
            };
            btn.FlatAppearance.BorderColor = ThemeManager.Primary;
            btn.FlatAppearance.BorderSize = 1;
            _slotFlow.Controls.Add(btn);
            if (slot.IsBooked)
            {
                btn.Enabled = false;
                btn.Cursor = Cursors.Default;
                Language.Apply(btn);
                btn.FlatAppearance.BorderColor = ThemeManager.Danger;
                btn.Paint += (_, e) =>
                {
                    e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    using var pen = new Pen(ThemeManager.Danger, 2);
                    e.Graphics.DrawLine(pen, 4, btn.Height - 5, btn.Width - 5, 4);
                };
                continue;
            }

            btn.Click += (_, _) =>
            {
                _selectedSlot = slot;
                Language.Bind(_lblSelectedSlot, () => Language.Format("Selected Slot: {0} ({1})", slot.FullDisplay, dentist.FullName));
                foreach (var b in _slotButtons)
                {
                    bool selected = b == btn;
                    b.BackColor = selected ? ThemeManager.Primary : ThemeManager.Surface;
                    b.ForeColor = selected ? Color.White : ThemeManager.TextPrimary;
                }
            };
            _slotButtons.Add(btn);
        }
    }

    private void BtnSubmit_Click(object? sender, EventArgs e)
    {
        try
        {
            if (SessionManager.CurrentUser is null) return;

            if (_selectedSlot is null)
            {
                ShowMessage("Please select an available time slot.", isError: true);
                return;
            }
            if (string.IsNullOrWhiteSpace(_txtReason.Text))
            {
                ShowMessage("Please enter a reason for your visit.", isError: true);
                return;
            }

            var result = AppServices.Appointments.BookAppointment(
                SessionManager.CurrentUser.Id,
                _selectedSlot.Id,
                _txtReason.Text.Trim());

            if (!result.Success)
            {
                ShowMessage(result.Message, isError: true);
                LoadSlots();
                return;
            }

            _txtReason.Clear();
            _onBooked();
            NotificationHelper.ShowSuccess(this, result.Message, "Booking Submitted");
        }
        catch (Exception)
        {
            ShowMessage("Unable to refresh booking details. Check My Appointments before retrying.", isError: true);
        }
    }

    private void ShowMessage(string text, bool isError)
    {
        _lblMessage.ForeColor = isError ? ThemeManager.Danger : ThemeManager.Success;
        Language.Set(_lblMessage, text);
    }
}
