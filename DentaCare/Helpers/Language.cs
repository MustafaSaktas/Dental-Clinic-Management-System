using System.Globalization;
using DentaCare.Models;

namespace DentaCare.Helpers;

internal static partial class Language
{
    private static string? preferenceFile;
    public static bool FormattingItems { get; private set; }
    public static bool IsTurkish { get; private set; }
    public static CultureInfo Culture => CultureInfo.GetCultureInfo(IsTurkish ? "tr-TR" : "en-US");

    public static void Load(string file)
    {
        preferenceFile = file;
        IsTurkish = false;
        try
        {
            IsTurkish = File.Exists(file) && File.ReadAllText(file).Trim() == "TR";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The English default also works without access to the preference file.
        }
    }

    public static string Text(string english) =>
        IsTurkish && Turkish.TryGetValue(english, out var translation) ? translation : english;

    public static string Format(string english, params object[] values) =>
        string.Format(Culture, Text(english), values);

    public static string Weekday(string day)
    {
        var days = CultureInfo.CurrentCulture.DateTimeFormat.AbbreviatedDayNames;
        int index = Array.IndexOf(days, day);
        return index < 0 ? day : Culture.DateTimeFormat.AbbreviatedDayNames[index];
    }

    public static void AddSelector(Form form, Control parent, Point location)
    {
        var picker = new Panel
        {
            Name = "languageSelector", Location = location, Size = new Size(82, 26),
            BackColor = parent.BackColor
        };
        bool dark = parent.BackColor == ThemeManager.Sidebar;
        var accent = dark ? ColorTranslator.FromHtml("#5EEAD4") : ThemeManager.Primary;
        var muted = dark ? ThemeManager.Border : ThemeManager.TextMuted;

        Button Option(string code, int x, int width, bool turkish)
        {
            var button = new Button
            {
                Text = code, Location = new Point(x, 0), Size = new Size(width, picker.Height),
                FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, CausesValidation = false,
                BackColor = parent.BackColor, UseCompatibleTextRendering = true
            };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = dark ? ThemeManager.SidebarHover : ThemeManager.Background;
            button.FlatAppearance.MouseDownBackColor = button.FlatAppearance.MouseOverBackColor;
            button.Click += (_, _) => SelectLanguage(turkish);
            button.Paint += (_, e) =>
            {
                if (IsTurkish != turkish) return;
                using var brush = new SolidBrush(accent);
                e.Graphics.FillRectangle(brush, 5, button.Height - 2, button.Width - 10, 2);
            };
            return button;
        }

        void SelectLanguage(bool turkish)
        {
            if (IsTurkish == turkish) return;
            IsTurkish = turkish;
            Apply(form);
            if (preferenceFile is null) return;
            try
            {
                File.WriteAllText(preferenceFile, IsTurkish ? "TR" : "ENG");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                NotificationHelper.ShowWarning(form, "Language preference could not be saved.");
            }
        }
        var slash = new Label
        {
            Text = "/", ForeColor = muted, TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(30, 0), Size = new Size(10, picker.Height), Font = ThemeManager.FontBody
        };
        picker.Controls.AddRange([Option("TR", 0, 30, true), slash, Option("ENG", 40, 42, false)]);
        parent.Controls.Add(picker);
        picker.BringToFront();
    }

    // Keep the original text or formatter on the control, never on a global event.
    public static void Bind(Control control, Func<string> caption)
    {
        control.Tag = caption;
        control.Text = caption();
    }

    public static void Set(Control control, string english) => Bind(control, () => Text(english));

    public static void Apply(Control control)
    {
        if (control.Tag is Func<string> caption)
            control.Text = caption();
        else if (control is Label or ButtonBase or Form)
        {
            string key = control.Text;
            if (control.Tag is null && Turkish.ContainsKey(key))
                Set(control, key);
        }

        if (control is Button { Tag: Availability slot } && slot.IsBooked)
            control.AccessibleName = $"{slot.TimeRangeDisplay} {Text("Booked")}";

        if (control is TextBox input)
        {
            // Only placeholders are translated. The edited value is never reassigned.
            if (input.Tag is null && input.PlaceholderText.Length > 0)
                input.Tag = input.PlaceholderText;
            if (input.Tag is string hint)
                input.PlaceholderText = Text(hint);
            return;
        }

        if (control is DataGridView grid)
        {
            foreach (DataGridViewColumn column in grid.Columns)
            {
                column.Tag ??= column.HeaderText;
                column.HeaderText = Text((string)column.Tag);
            }
            grid.Invalidate();
            return;
        }

        if (control.Name == "languageSelector")
        {
            control.AccessibleName = Text("Language");
            bool dark = control.BackColor == ThemeManager.Sidebar;
            foreach (var button in control.Controls.OfType<Button>())
            {
                bool active = button.Text == (IsTurkish ? "TR" : "ENG");
                button.Font = active ? ThemeManager.FontBodyBold : ThemeManager.FontBody;
                button.ForeColor = active
                    ? (dark ? Color.White : ThemeManager.TextPrimary)
                    : (dark ? ThemeManager.Border : ThemeManager.TextMuted);
            }
            return;
        }

        if (control is ComboBox combo)
        {
            // WinForms raises SelectedIndexChanged when refreshing display strings.
            FormattingItems = true;
            try
            {
                combo.FormattingEnabled = true;
                combo.Format -= FormatItem;
                combo.Format += FormatItem;
            }
            finally
            {
                FormattingItems = false;
            }
            return;
        }

        if (control is Controls.Shared.BarChartControl chart)
            chart.RefreshLabels();

        foreach (Control child in control.Controls)
            Apply(child);
    }

    public static string Specialty(string specialty, string room)
    {
        string title = Text(specialty);
        return string.IsNullOrWhiteSpace(room) ? title : $"{title}, {Text("Room")} {room}";
    }

    private static void FormatItem(object? sender, ListControlConvertEventArgs e)
    {
        // Display only. Filters still read the original SelectedItem.
        if (e.ListItem is DentistProfile dentist)
            e.Value = $"{dentist.FullName} ({Specialty(dentist.Specialty, dentist.Room)})";
        else if (e.ListItem is string item)
            e.Value = Text(item);
    }
}
