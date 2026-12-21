using DentaCare.Controls.Dentist;
using DentaCare.Helpers;

namespace DentaCare.Forms.Dentist;

public class DentistMainForm : Form
{
    private readonly Panel _contentHost;
    private readonly Label _lblPageTitle;
    private readonly Label _lblUserBadge;
    private readonly List<Button> _navButtons = [];

    private readonly DentistDashboardControl _dashboard;
    private readonly AppointmentManagementControl _appointments;
    private readonly PatientManagementControl _patients;
    private readonly TreatmentManagementControl _treatments;
    private readonly ScheduleManagementControl _schedule;
    private readonly ReportsControl _reports;

    public DentistMainForm()
    {
        Text = "DentaCare - Dentist Portal";
        ClientSize = new Size(1280, 800);
        MinimumSize = new Size(1024, 680);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = ThemeManager.Background;
        Font = ThemeManager.FontBody;

        var sidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 240,
            BackColor = ThemeManager.Sidebar
        };

        var brandBox = new Panel
        {
            Dock = DockStyle.Top,
            Height = 92,
            BackColor = ThemeManager.Sidebar,
            Padding = new Padding(22, 20, 16, 12)
        };
        brandBox.Controls.Add(new Label
        {
            Text = "DentaCare",
            Font = new Font("Segoe UI", 19F, FontStyle.Bold),
            ForeColor = Color.White,
            Location = new Point(20, 18),
            AutoSize = true
        });
        brandBox.Controls.Add(new Label
        {
            Text = "DENTIST PORTAL",
            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            ForeColor = ColorTranslator.FromHtml("#5EEAD4"),
            Location = new Point(22, 54),
            AutoSize = true
        });

        var btnLogout = ThemeManager.CreateSidebarButton("Logout");
        btnLogout.Dock = DockStyle.Bottom;
        btnLogout.ForeColor = ColorTranslator.FromHtml("#FCA5A5");
        btnLogout.Click += (_, _) =>
        {
            AppServices.Auth.Logout();
            Close();
        };

        var navPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ThemeManager.Sidebar,
            Padding = new Padding(0, 12, 0, 12)
        };

        var topBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 64,
            BackColor = ThemeManager.Surface,
            Padding = new Padding(24, 0, 24, 0)
        };
        topBar.Paint += (_, e) =>
        {
            using var pen = new Pen(ThemeManager.Border, 1);
            e.Graphics.DrawLine(pen, 0, topBar.Height - 1, topBar.Width, topBar.Height - 1);
        };

        _lblPageTitle = new Label
        {
            Text = "Dashboard",
            Font = ThemeManager.FontTitle,
            ForeColor = ThemeManager.TextPrimary,
            Dock = DockStyle.Left,
            AutoSize = true,
            Padding = new Padding(0, 16, 0, 0)
        };

        var userBox = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            WrapContents = false,
            Padding = new Padding(0, 14, 0, 0)
        };

        string dentistName = SessionManager.CurrentUser?.FullName ?? "Dentist";
        var profile = SessionManager.CurrentUser != null
            ? AppServices.Dentists.GetDentistProfile(SessionManager.CurrentUser.Id)
            : null;
        string badgeText = profile is not null ? $"{dentistName} • Room {profile.Room}" : dentistName;

        _lblUserBadge = new Label
        {
            Text = badgeText,
            Font = ThemeManager.FontBodyBold,
            ForeColor = ThemeManager.TextPrimary,
            AutoSize = true,
            Margin = new Padding(12, 8, 0, 0)
        };

        var lblDate = new Label
        {
            Text = DateTime.Now.ToString("ddd, dd MMM yyyy"),
            Font = ThemeManager.FontSmall,
            ForeColor = ThemeManager.TextMuted,
            AutoSize = true,
            Margin = new Padding(16, 10, 12, 0)
        };

        userBox.Controls.Add(_lblUserBadge);
        userBox.Controls.Add(lblDate);

        topBar.Controls.Add(_lblPageTitle);
        topBar.Controls.Add(userBox);

        _contentHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ThemeManager.Background,
            Padding = new Padding(24)
        };

        _dashboard = new DentistDashboardControl();
        _appointments = new AppointmentManagementControl();
        _patients = new PatientManagementControl();
        _treatments = new TreatmentManagementControl();
        _schedule = new ScheduleManagementControl();
        _reports = new ReportsControl();

        // Add buttons in reverse order because DockStyle.Top stacks bottom-up
        AddNavButton(navPanel, "Reports", _reports, () => _reports.RefreshData());
        AddNavButton(navPanel, "Schedule", _schedule, () => _schedule.RefreshData());
        AddNavButton(navPanel, "Treatments", _treatments, () => _treatments.RefreshData());
        AddNavButton(navPanel, "Patients", _patients, () => _patients.RefreshData());
        AddNavButton(navPanel, "Appointments", _appointments, () => _appointments.RefreshData());
        var btnDashboard = AddNavButton(navPanel, "Dashboard", _dashboard, () => _dashboard.RefreshData());

        sidebar.Controls.Add(navPanel);
        sidebar.Controls.Add(btnLogout);
        sidebar.Controls.Add(brandBox);

        var mainArea = new Panel { Dock = DockStyle.Fill };
        mainArea.Controls.Add(_contentHost);
        mainArea.Controls.Add(topBar);

        Controls.Add(mainArea);
        Controls.Add(sidebar);

        ShowPage(btnDashboard, "Dashboard", _dashboard, () => _dashboard.RefreshData());
    }

    private Button AddNavButton(Panel parent, string text, Control page, Action onRefresh)
    {
        var btn = ThemeManager.CreateSidebarButton(text);
        _navButtons.Add(btn);
        btn.Click += (_, _) => ShowPage(btn, text, page, onRefresh);
        parent.Controls.Add(btn);
        return btn;
    }

    private void ShowPage(Button activeBtn, string title, Control page, Action onRefresh)
    {
        ThemeManager.SetSidebarButtonActive(activeBtn, _navButtons);
        _lblPageTitle.Text = title;
        _contentHost.Controls.Clear();
        page.Dock = DockStyle.Fill;
        _contentHost.Controls.Add(page);
        onRefresh();
    }
}
