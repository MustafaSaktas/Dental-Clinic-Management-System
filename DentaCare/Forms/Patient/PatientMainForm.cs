using DentaCare.Controls.Patient;
using DentaCare.Helpers;

namespace DentaCare.Forms.Patient;

public class PatientMainForm : Form
{
    private readonly Panel _contentHost;
    private readonly Label _lblPageTitle;
    private readonly Label _lblUserBadge;
    private readonly List<Button> _navButtons = [];

    private readonly PatientDashboardControl _dashboard;
    private readonly BookAppointmentControl _bookAppointment;
    private readonly MyAppointmentsControl _myAppointments;
    private readonly TreatmentHistoryControl _treatmentHistory;
    private readonly MyProfileControl _myProfile;

    public PatientMainForm()
    {
        Text = "DentaCare - Patient Portal";
        ClientSize = new Size(1280, 800);
        MinimumSize = new Size(1024, 680);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = ThemeManager.Background;
        Font = ThemeManager.FontBody;

        // Sidebar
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
            Text = "PATIENT PORTAL",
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

        // Top bar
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
            TextAlign = ContentAlignment.MiddleLeft,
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

        _lblUserBadge = new Label
        {
            Text = SessionManager.CurrentUser?.FullName ?? "Patient",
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

        // Initialize pages
        _dashboard = new PatientDashboardControl(NavigateToBookAppointment, NavigateToMyAppointments);
        _bookAppointment = new BookAppointmentControl(NavigateToMyAppointments);
        _myAppointments = new MyAppointmentsControl();
        _treatmentHistory = new TreatmentHistoryControl();
        _myProfile = new MyProfileControl(() =>
        {
            _lblUserBadge.Text = SessionManager.CurrentUser?.FullName ?? "Patient";
        });

        // Navigation buttons (add in reverse because DockStyle.Top stacks bottom-up)
        var btnProfile = AddNavButton(navPanel, "My Profile", _myProfile, () => _myProfile.RefreshData());
        var btnTreatments = AddNavButton(navPanel, "Treatment History", _treatmentHistory, () => _treatmentHistory.RefreshData());
        var btnAppointments = AddNavButton(navPanel, "My Appointments", _myAppointments, () => _myAppointments.RefreshData());
        var btnBook = AddNavButton(navPanel, "Book Appointment", _bookAppointment, () => _bookAppointment.RefreshData());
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

        // Keep refs used by helper methods
        _navMap["Book"] = (btnBook, "Book Appointment", _bookAppointment, () => _bookAppointment.RefreshData());
        _navMap["Appointments"] = (btnAppointments, "My Appointments", _myAppointments, () => _myAppointments.RefreshData());
        _ = btnProfile; _ = btnTreatments;
    }

    private readonly Dictionary<string, (Button Btn, string Title, Control Page, Action Refresh)> _navMap = [];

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

    private void NavigateToBookAppointment()
    {
        var item = _navMap["Book"];
        ShowPage(item.Btn, item.Title, item.Page, item.Refresh);
    }

    private void NavigateToMyAppointments()
    {
        var item = _navMap["Appointments"];
        ShowPage(item.Btn, item.Title, item.Page, item.Refresh);
    }
}
