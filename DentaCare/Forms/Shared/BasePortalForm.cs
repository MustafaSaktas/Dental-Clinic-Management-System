using DentaCare.Helpers;

namespace DentaCare.Forms.Shared;

/// <summary>
/// Shared portal layout (left sidebar, top header bar, user badge, logout, page navigation)
/// reused by both PatientMainForm and DentistMainForm to avoid duplicating UI chrome.
/// </summary>
public abstract class BasePortalForm : Form
{
    private readonly Panel _navPanel;
    private readonly Panel _contentHost;
    private readonly Label _lblPageTitle;
    private readonly Label _lblUserBadge;
    private readonly List<Button> _navButtons = [];
    private readonly Dictionary<string, (Button Btn, string Title, Control Page, Action Refresh)> _pages = [];

    protected BasePortalForm(string windowTitle, string portalSubtitle, string userBadgeText)
    {
        Text = windowTitle;
        ThemeManager.ApplyAppIcon(this);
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
            Text = portalSubtitle,
            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            ForeColor = ColorTranslator.FromHtml("#5EEAD4"),
            Location = new Point(22, 61),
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

        _navPanel = new Panel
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
            Text = userBadgeText,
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

        sidebar.Controls.Add(_navPanel);
        sidebar.Controls.Add(btnLogout);
        sidebar.Controls.Add(brandBox);

        var mainArea = new Panel { Dock = DockStyle.Fill };
        mainArea.Controls.Add(_contentHost);
        mainArea.Controls.Add(topBar);

        Controls.Add(mainArea);
        Controls.Add(sidebar);
        Language.AddSelector(this, brandBox, new Point(148, 55));
        _lblUserBadge.Tag = "user";
        Language.Bind(lblDate, () => DateTime.Now.ToString("ddd, dd MMM yyyy", Language.Culture));
    }

    protected void LocalizeBadge(Func<string> caption) => Language.Bind(_lblUserBadge, caption);

    protected void SetUserBadgeText(string text) => _lblUserBadge.Text = text;

    /// <summary>
    /// Register navigation pages in top-to-bottom visual order.
    /// </summary>
    protected void RegisterPages(params (string Key, string Title, Control Page, Action Refresh)[] items)
    {
        // Add in reverse order because DockStyle.Top stacks bottom-up in WinForms.
        for (int i = items.Length - 1; i >= 0; i--)
        {
            var item = items[i];
            var btn = ThemeManager.CreateSidebarButton(item.Title);
            _navButtons.Add(btn);
            _pages[item.Key] = (btn, item.Title, item.Page, item.Refresh);

            string key = item.Key;
            btn.Click += (_, _) => NavigateTo(key);
            _navPanel.Controls.Add(btn);
        }
        Language.Apply(this);
    }

    protected void NavigateTo(string key)
    {
        if (!_pages.TryGetValue(key, out var item)) return;
        ThemeManager.SetSidebarButtonActive(item.Btn, _navButtons);
        Language.Set(_lblPageTitle, item.Title);
        _contentHost.Controls.Clear();
        item.Page.Dock = DockStyle.Fill;
        _contentHost.Controls.Add(item.Page);
        Language.Apply(item.Page);
        item.Refresh();
    }
}
