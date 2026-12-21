using DentaCare.Helpers;
using DentaCare.Models;

namespace DentaCare.Controls.Dentist;

public class ScheduleManagementControl : UserControl
{
    private readonly DateTimePicker _dtpDate;
    private readonly DateTimePicker _dtpStart;
    private readonly DateTimePicker _dtpEnd;
    private readonly DataGridView _grid;
    private List<Availability> _slots = [];

    public ScheduleManagementControl()
    {
        BackColor = ThemeManager.Background;
        Font = ThemeManager.FontBody;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 118));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Add slot card
        var addCard = ThemeManager.CreateCard(new Padding(20));
        addCard.Dock = DockStyle.Fill;
        addCard.Margin = new Padding(0, 0, 0, 14);

        addCard.Controls.Add(new Label
        {
            Text = "Add Available Working Slot",
            Font = ThemeManager.FontHeading,
            ForeColor = ThemeManager.TextPrimary,
            Location = new Point(20, 12),
            AutoSize = true
        });

        int y = 52;
        addCard.Controls.Add(new Label { Text = "Date", Font = ThemeManager.FontBodyBold, Location = new Point(20, y - 18), AutoSize = true });
        _dtpDate = new DateTimePicker { Location = new Point(20, y), Width = 150, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(1) };
        _dtpDate.ValueChanged += (_, _) => LoadSlots();

        addCard.Controls.Add(new Label { Text = "Start Time", Font = ThemeManager.FontBodyBold, Location = new Point(190, y - 18), AutoSize = true });
        _dtpStart = new DateTimePicker
        {
            Location = new Point(190, y),
            Width = 110,
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "HH:mm",
            ShowUpDown = true,
            Value = DateTime.Today.AddHours(9)
        };

        addCard.Controls.Add(new Label { Text = "End Time", Font = ThemeManager.FontBodyBold, Location = new Point(320, y - 18), AutoSize = true });
        _dtpEnd = new DateTimePicker
        {
            Location = new Point(320, y),
            Width = 110,
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "HH:mm",
            ShowUpDown = true,
            Value = DateTime.Today.AddHours(10)
        };

        var btnAdd = ThemeManager.CreatePrimaryButton("+ Add Slot", 130, 34);
        btnAdd.Location = new Point(454, y - 4);
        btnAdd.Click += BtnAdd_Click;

        var btnShowAll = ThemeManager.CreateSecondaryButton("Show All Days", 130, 34);
        btnShowAll.Location = new Point(598, y - 4);
        btnShowAll.Click += (_, _) => LoadSlots(showAll: true);

        addCard.Controls.AddRange([_dtpDate, _dtpStart, _dtpEnd, btnAdd, btnShowAll]);

        // Slots list card
        var listCard = ThemeManager.CreateCard(new Padding(18));
        listCard.Dock = DockStyle.Fill;

        var header = new Panel { Dock = DockStyle.Top, Height = 44 };
        header.Controls.Add(new Label
        {
            Text = "Working Time Slots",
            Font = ThemeManager.FontHeading,
            ForeColor = ThemeManager.TextPrimary,
            Dock = DockStyle.Left,
            AutoSize = true,
            Padding = new Padding(0, 6, 0, 0)
        });

        var btnDelete = ThemeManager.CreateDangerButton("Delete Slot", 120, 34);
        btnDelete.Dock = DockStyle.Right;
        btnDelete.Click += BtnDelete_Click;
        header.Controls.Add(btnDelete);

        _grid = ThemeManager.CreateStyledGrid();
        _grid.Columns.Add("Date", "Date");
        _grid.Columns.Add("Start", "Start");
        _grid.Columns.Add("End", "End");
        _grid.Columns.Add("State", "Booking State");
        _grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.RowIndex < _slots.Count && _grid.Columns[e.ColumnIndex].Name == "State")
            {
                bool booked = _slots[e.RowIndex].IsBooked;
                e.CellStyle!.ForeColor = booked ? ThemeManager.Warning : ThemeManager.Success;
                e.CellStyle.Font = ThemeManager.FontBodyBold;
            }
        };

        listCard.Controls.Add(_grid);
        listCard.Controls.Add(header);

        layout.Controls.Add(addCard, 0, 0);
        layout.Controls.Add(listCard, 0, 1);
        Controls.Add(layout);
    }

    public void RefreshData() => LoadSlots(showAll: true);

    private void LoadSlots(bool showAll = false)
    {
        if (SessionManager.CurrentUser is null) return;
        _slots = AppServices.Availability
            .GetSlotsForDentist(SessionManager.CurrentUser.Id, showAll ? null : _dtpDate.Value.Date)
            .OrderByDescending(s => s.SlotStart)
            .ToList();

        _grid.Rows.Clear();
        foreach (var s in _slots)
            _grid.Rows.Add(s.SlotStart.ToString("ddd, dd MMM yyyy"), s.SlotStart.ToString("HH:mm"), s.SlotEnd.ToString("HH:mm"), s.IsBooked ? "Booked" : "Available");
    }

    private void BtnAdd_Click(object? sender, EventArgs e)
    {
        if (SessionManager.CurrentUser is null) return;
        var date = _dtpDate.Value.Date;
        var start = date + _dtpStart.Value.TimeOfDay;
        var end = date + _dtpEnd.Value.TimeOfDay;

        var res = AppServices.Availability.AddSlot(SessionManager.CurrentUser.Id, start, end);
        MessageBox.Show(res.Message, res.Success ? "Slot Added" : "Validation",
            MessageBoxButtons.OK, res.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        if (res.Success) LoadSlots(showAll: false);
    }

    private void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (SessionManager.CurrentUser is null) return;
        if (_grid.CurrentRow is null || _grid.CurrentRow.Index >= _slots.Count)
        {
            MessageBox.Show("Please select a slot to delete.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var slot = _slots[_grid.CurrentRow.Index];
        var res = AppServices.Availability.DeleteSlot(slot.Id, SessionManager.CurrentUser.Id);
        MessageBox.Show(res.Message, res.Success ? "Deleted" : "Cannot Delete",
            MessageBoxButtons.OK, res.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        if (res.Success) LoadSlots(showAll: true);
    }
}
