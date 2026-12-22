using DentaCare.Helpers;
using DentaCare.Models;

namespace DentaCare.Controls.Dentist;

public class ScheduleManagementControl : UserControl
{
    private readonly DateTimePicker _dtpDate;
    private readonly DateTimePicker _dtpStart;
    private readonly DateTimePicker _dtpEnd;
    private readonly DataGridView _grid;
    private readonly Label _lblViewMode;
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
        var titleFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            WrapContents = false,
            Padding = new Padding(0, 6, 0, 0)
        };
        titleFlow.Controls.Add(new Label
        {
            Text = "Working Time Slots",
            Font = ThemeManager.FontHeading,
            ForeColor = ThemeManager.TextPrimary,
            AutoSize = true
        });
        _lblViewMode = new Label
        {
            Text = "Showing: All Days",
            Font = ThemeManager.FontSmall,
            ForeColor = ThemeManager.TextMuted,
            AutoSize = true,
            Margin = new Padding(14, 7, 0, 0)
        };
        titleFlow.Controls.Add(_lblViewMode);
        header.Controls.Add(titleFlow);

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
                e.Value = Language.Text(booked ? "Booked" : "Available");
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
        Language.Bind(_lblViewMode, () => showAll ? Language.Text("Showing: All Days")
            : Language.Format("Showing: {0}", _dtpDate.Value.ToString("dd MMM yyyy", Language.Culture)));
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
        NotificationHelper.ShowResult(this, res.Success, res.Message, "Slot Added", "Validation");
        if (res.Success) LoadSlots(showAll: false);
    }

    private void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (SessionManager.CurrentUser is null) return;
        if (_grid.CurrentRow is null || _grid.CurrentRow.Index >= _slots.Count)
        {
            NotificationHelper.ShowInfo(this, "Please select a slot to delete.");
            return;
        }

        var slot = _slots[_grid.CurrentRow.Index];
        var res = AppServices.Availability.DeleteSlot(slot.Id, SessionManager.CurrentUser.Id);
        NotificationHelper.ShowResult(this, res.Success, res.Message, "Slot Deleted", "Cannot Delete");
        if (res.Success) LoadSlots(showAll: true);
    }
}
