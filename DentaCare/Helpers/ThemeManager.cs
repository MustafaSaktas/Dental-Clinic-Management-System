using DentaCare.Models;

namespace DentaCare.Helpers;

/// <summary>
/// Centralized color palette, typography, and WinForms control styling helpers.
/// Matches the DentaCare design specification.
/// </summary>
public static class ThemeManager
{
    public static readonly Color Primary = ColorTranslator.FromHtml("#0D9488");
    public static readonly Color PrimaryHover = ColorTranslator.FromHtml("#0F766E");
    public static readonly Color Sidebar = ColorTranslator.FromHtml("#164E63");
    public static readonly Color SidebarActive = ColorTranslator.FromHtml("#0D9488");
    public static readonly Color SidebarHover = ColorTranslator.FromHtml("#1E647D");
    public static readonly Color Background = ColorTranslator.FromHtml("#F0F9FF");
    public static readonly Color Surface = ColorTranslator.FromHtml("#FFFFFF");
    public static readonly Color Border = ColorTranslator.FromHtml("#CBD5E1");
    public static readonly Color TextPrimary = ColorTranslator.FromHtml("#1E293B");
    public static readonly Color TextMuted = ColorTranslator.FromHtml("#64748B");
    public static readonly Color Success = ColorTranslator.FromHtml("#16A34A");
    public static readonly Color Warning = ColorTranslator.FromHtml("#F59E0B");
    public static readonly Color Danger = ColorTranslator.FromHtml("#DC2626");
    public static readonly Color NeutralBadge = ColorTranslator.FromHtml("#E2E8F0");

    public static readonly Font FontTitle = new("Segoe UI", 18F, FontStyle.Bold);
    public static readonly Font FontHeading = new("Segoe UI", 13F, FontStyle.Bold);
    public static readonly Font FontSubheading = new("Segoe UI", 10.5F, FontStyle.Bold);
    public static readonly Font FontBody = new("Segoe UI", 9.5F, FontStyle.Regular);
    public static readonly Font FontBodyBold = new("Segoe UI", 9.5F, FontStyle.Bold);
    public static readonly Font FontSmall = new("Segoe UI", 8.5F, FontStyle.Regular);
    public static readonly Font FontKpi = new("Segoe UI", 22F, FontStyle.Bold);
    public static readonly Font FontNav = new("Segoe UI", 10F, FontStyle.Regular);
    public static readonly Font FontNavBold = new("Segoe UI", 10F, FontStyle.Bold);

    private static readonly Lazy<Icon?> CachedAppIcon = new(() =>
    {
        try
        {
            using var stream = typeof(ThemeManager).Assembly.GetManifestResourceStream("DentaCare.Resources.dentacare.ico");
            if (stream is not null)
                return new Icon(stream);

            return Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        catch
        {
            return null;
        }
    });

    public static void ApplyAppIcon(Form form)
    {
        if (CachedAppIcon.Value is { } icon)
            form.Icon = icon;
    }

    public static Button CreatePrimaryButton(string text, int width = 140, int height = 38)
    {
        var btn = new Button
        {
            Text = text,
            Width = width,
            Height = height,
            BackColor = Primary,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = FontBodyBold,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = PrimaryHover;
        return btn;
    }

    public static Button CreateSecondaryButton(string text, int width = 140, int height = 38)
    {
        var btn = new Button
        {
            Text = text,
            Width = width,
            Height = height,
            BackColor = Surface,
            ForeColor = TextPrimary,
            FlatStyle = FlatStyle.Flat,
            Font = FontBodyBold,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        btn.FlatAppearance.BorderColor = Border;
        btn.FlatAppearance.BorderSize = 1;
        btn.FlatAppearance.MouseOverBackColor = Background;
        return btn;
    }

    public static Button CreateDangerButton(string text, int width = 120, int height = 36)
    {
        var btn = new Button
        {
            Text = text,
            Width = width,
            Height = height,
            BackColor = Danger,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = FontBodyBold,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = ColorTranslator.FromHtml("#B91C1C");
        return btn;
    }

    public static Button CreateSuccessButton(string text, int width = 120, int height = 36)
    {
        var btn = new Button
        {
            Text = text,
            Width = width,
            Height = height,
            BackColor = Success,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = FontBodyBold,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = ColorTranslator.FromHtml("#15803D");
        return btn;
    }

    public static Button CreateSidebarButton(string text)
    {
        var btn = new Button
        {
            Text = text,
            Padding = new Padding(12, 0, 0, 0),
            Dock = DockStyle.Top,
            Height = 46,
            BackColor = Sidebar,
            ForeColor = Color.FromArgb(226, 232, 240),
            FlatStyle = FlatStyle.Flat,
            Font = FontNav,
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = SidebarHover;
        return btn;
    }

    public static void SetSidebarButtonActive(Button activeButton, IEnumerable<Button> allButtons)
    {
        foreach (var btn in allButtons)
        {
            bool isActive = btn == activeButton;
            btn.BackColor = isActive ? SidebarActive : Sidebar;
            btn.ForeColor = isActive ? Color.White : Color.FromArgb(226, 232, 240);
            btn.Font = isActive ? FontNavBold : FontNav;
        }
    }

    public static Panel CreateCard(Padding? padding = null)
    {
        var panel = new Panel
        {
            BackColor = Surface,
            Padding = padding ?? new Padding(16)
        };
        ApplyPanelBorder(panel);
        return panel;
    }

    public static void ConfigurePhoneInput(TextBox input)
    {
        input.PlaceholderText = "e.g. 0555 123 4567";
        var hint = new ToolTip();
        input.Disposed += (_, _) => hint.Dispose();
        string previous = input.Text;

        // Let users correct old invalid numbers one character at a time.
        static bool Allowed(char c) => char.IsAsciiDigit(c) || " +()-".Contains(c);
        input.KeyPress += (_, e) =>
        {
            if (char.IsControl(e.KeyChar) || Allowed(e.KeyChar)) return;
            e.Handled = true;
            hint.Show(Language.Text(ValidationHelper.PhoneError), input, 0, input.Height, 3500);
        };

        // Reject an invalid paste as a whole, without changing the number.
        input.TextChanged += (_, _) =>
        {
            string text = input.Text;
            bool correcting = text.Length < previous.Length && previous.Any(c => !Allowed(c));
            if (input.Focused && text != previous && !correcting &&
                (text.Skip(1).Contains('+') || !text.All(Allowed)))
            {
                int caret = input.SelectionStart;
                input.Text = previous;
                input.SelectionStart = Math.Max(0, caret - (text.Length - previous.Length));
                hint.Show(Language.Text(ValidationHelper.PhoneError), input, 0, input.Height, 3500);
                return;
            }
            previous = text;
        };
    }

    public static void ApplyPanelBorder(Panel panel)
    {
        // Resizing can leave the old right and bottom edges inside the new bounds.
        panel.ClientSizeChanged += (_, _) => panel.Invalidate();
        panel.Paint += (_, e) =>
        {
            var size = panel.ClientSize;
            if (size.Width < 2 || size.Height < 2) return;

            using var pen = new Pen(Border, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, size.Width - 1, size.Height - 1);
        };
    }

    public static Panel CreateKpiCard(string title, out Label valueLabel, Color accentColor, string subtitle = "")
    {
        var card = CreateCard(new Padding(16));
        card.Height = 112;

        var accentBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 4,
            BackColor = accentColor
        };

        var lblTitle = new Label
        {
            Text = title.ToUpperInvariant(),
            Font = FontSmall,
            ForeColor = TextMuted,
            Dock = DockStyle.Top,
            Height = 22,
            Padding = new Padding(0, 6, 0, 0)
        };

        valueLabel = new Label
        {
            Text = "0",
            Font = FontKpi,
            ForeColor = TextPrimary,
            Dock = DockStyle.Top,
            Height = 44
        };

        var lblSub = new Label
        {
            Text = subtitle,
            Font = FontSmall,
            ForeColor = TextMuted,
            Dock = DockStyle.Fill
        };

        Language.Bind(lblTitle, () => Language.Text(title).ToUpper(Language.Culture));
        card.Controls.Add(lblSub);
        card.Controls.Add(valueLabel);
        card.Controls.Add(lblTitle);
        card.Controls.Add(accentBar);
        return card;
    }

    public static DataGridView CreateStyledGrid()
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Surface,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            GridColor = ColorTranslator.FromHtml("#E2E8F0"),
            RowHeadersVisible = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            EnableHeadersVisualStyles = false,
            Font = FontBody
        };

        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersDefaultCellStyle.BackColor = ColorTranslator.FromHtml("#F1F5F9");
        grid.ColumnHeadersDefaultCellStyle.ForeColor = TextPrimary;
        grid.ColumnHeadersDefaultCellStyle.Font = FontBodyBold;
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 6, 8, 6);
        grid.ColumnHeadersHeight = 40;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

        grid.DefaultCellStyle.SelectionBackColor = ColorTranslator.FromHtml("#CCFBF1");
        grid.DefaultCellStyle.SelectionForeColor = TextPrimary;
        grid.DefaultCellStyle.ForeColor = TextPrimary;
        grid.DefaultCellStyle.Padding = new Padding(8, 4, 8, 4);
        grid.RowTemplate.Height = 36;
        grid.AlternatingRowsDefaultCellStyle.BackColor = ColorTranslator.FromHtml("#F8FAFC");

        return grid;
    }

    public static TextBox CreateInputTextBox(bool isPassword = false) => new()
    {
        Font = new Font("Segoe UI", 10F),
        BorderStyle = BorderStyle.FixedSingle,
        BackColor = Surface,
        ForeColor = TextPrimary,
        UseSystemPasswordChar = isPassword
    };

    public static Color GetStatusColor(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Confirmed => Success,
        AppointmentStatus.Pending => Warning,
        AppointmentStatus.Completed => Primary,
        AppointmentStatus.Rejected => Danger,
        AppointmentStatus.Cancelled => TextMuted,
        _ => TextMuted
    };

    public static void StyleStatusCell(DataGridViewCellFormattingEventArgs e, AppointmentStatus status)
    {
        e.Value = Language.Text(status.ToString());
        e.CellStyle!.ForeColor = GetStatusColor(status);
        e.CellStyle.Font = FontBodyBold;
    }
}
