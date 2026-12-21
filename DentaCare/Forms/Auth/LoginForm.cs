using DentaCare.Forms.Dentist;
using DentaCare.Forms.Patient;
using DentaCare.Helpers;
using DentaCare.Models;

namespace DentaCare.Forms.Auth;

public class LoginForm : Form
{
    private readonly TextBox _txtUsername;
    private readonly TextBox _txtPassword;
    private readonly CheckBox _chkShowPassword;
    private readonly Label _lblError;

    public LoginForm()
    {
        Text = "DentaCare - Sign In";
        ThemeManager.ApplyAppIcon(this);
        ClientSize = new Size(900, 550);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = ThemeManager.Surface;
        Font = ThemeManager.FontBody;

        // Left branding panel
        var brandPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 370,
            BackColor = ThemeManager.Sidebar,
            Padding = new Padding(36)
        };

        var lblLogo = new Label
        {
            Text = "DentaCare",
            Font = new Font("Segoe UI", 28F, FontStyle.Bold),
            ForeColor = Color.White,
            Location = new Point(36, 95),
            AutoSize = true
        };

        var lblTagline = new Label
        {
            Text = "Dental Clinic & Appointment\nManagement System",
            Font = new Font("Segoe UI", 12F, FontStyle.Regular),
            ForeColor = ColorTranslator.FromHtml("#BAE6FD"),
            Location = new Point(38, 152),
            AutoSize = true
        };

        var accentLine = new Panel
        {
            BackColor = ThemeManager.Primary,
            Location = new Point(38, 222),
            Size = new Size(72, 4)
        };

        var lblFeatures = new Label
        {
            Text = "✓  Easy Online Appointment Booking\n\n" +
                   "✓  Dentist Schedule Management\n\n" +
                   "✓  Digital Treatment History\n\n" +
                   "✓  Clinic Statistics & Reports",
            Font = new Font("Segoe UI", 10F, FontStyle.Regular),
            ForeColor = Color.FromArgb(226, 232, 240),
            Location = new Point(38, 256),
            Size = new Size(300, 170)
        };

        var lblFooter = new Label
        {
            Text = "Demo Mode (Mock Data) • Ready for SQLite",
            Font = ThemeManager.FontSmall,
            ForeColor = ColorTranslator.FromHtml("#94A3B8"),
            Dock = DockStyle.Bottom,
            Height = 24
        };

        brandPanel.Controls.AddRange([lblLogo, lblTagline, accentLine, lblFeatures, lblFooter]);

        // Right login form panel
        var formPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ThemeManager.Surface,
            Padding = new Padding(60, 50, 60, 40)
        };

        var lblWelcome = new Label
        {
            Text = "Welcome Back",
            Font = new Font("Segoe UI", 22F, FontStyle.Bold),
            ForeColor = ThemeManager.TextPrimary,
            Location = new Point(60, 58),
            AutoSize = true
        };

        var lblSub = new Label
        {
            Text = "Sign in to access your patient or dentist dashboard",
            Font = ThemeManager.FontBody,
            ForeColor = ThemeManager.TextMuted,
            Location = new Point(62, 102),
            AutoSize = true
        };

        var lblUser = new Label
        {
            Text = "Username",
            Font = ThemeManager.FontBodyBold,
            ForeColor = ThemeManager.TextPrimary,
            Location = new Point(62, 152),
            AutoSize = true
        };

        _txtUsername = ThemeManager.CreateInputTextBox();
        _txtUsername.Location = new Point(62, 176);
        _txtUsername.Width = 400;

        var lblPass = new Label
        {
            Text = "Password",
            Font = ThemeManager.FontBodyBold,
            ForeColor = ThemeManager.TextPrimary,
            Location = new Point(62, 222),
            AutoSize = true
        };

        _txtPassword = ThemeManager.CreateInputTextBox(isPassword: true);
        _txtPassword.Location = new Point(62, 246);
        _txtPassword.Width = 400;

        _chkShowPassword = new CheckBox
        {
            Text = "Show password",
            Font = ThemeManager.FontSmall,
            ForeColor = ThemeManager.TextMuted,
            Location = new Point(62, 282),
            AutoSize = true
        };
        _chkShowPassword.CheckedChanged += (_, _) => _txtPassword.UseSystemPasswordChar = !_chkShowPassword.Checked;

        _lblError = new Label
        {
            Text = "",
            Font = ThemeManager.FontSmall,
            ForeColor = ThemeManager.Danger,
            Location = new Point(62, 310),
            Size = new Size(400, 22)
        };

        var btnLogin = ThemeManager.CreatePrimaryButton("Sign In", 400, 42);
        btnLogin.Location = new Point(62, 338);
        btnLogin.Click += BtnLogin_Click;
        AcceptButton = btnLogin;

        var lblNoAccount = new Label
        {
            Text = "New patient?",
            Font = ThemeManager.FontBody,
            ForeColor = ThemeManager.TextMuted,
            Location = new Point(62, 396),
            AutoSize = true
        };

        var lnkRegister = new LinkLabel
        {
            Text = "Create a patient account",
            Font = ThemeManager.FontBodyBold,
            LinkColor = ThemeManager.Primary,
            ActiveLinkColor = ThemeManager.PrimaryHover,
            Location = new Point(148, 396),
            AutoSize = true
        };
        lnkRegister.LinkClicked += (_, _) =>
        {
            using var reg = new RegisterForm();
            if (reg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrEmpty(reg.RegisteredUsername))
            {
                _txtUsername.Text = reg.RegisteredUsername;
                _txtPassword.Clear();
                _txtPassword.Focus();
            }
        };

        // Demo quick-fill section
        var demoBox = new Panel
        {
            Location = new Point(62, 442),
            Size = new Size(400, 68),
            BackColor = ThemeManager.Background
        };
        demoBox.Paint += (_, e) =>
        {
            using var pen = new Pen(ThemeManager.Border, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, demoBox.Width - 1, demoBox.Height - 1);
        };

        var lblDemo = new Label
        {
            Text = "Quick demo login (password: 1234):",
            Font = ThemeManager.FontSmall,
            ForeColor = ThemeManager.TextMuted,
            Location = new Point(12, 8),
            AutoSize = true
        };

        var btnDemoPatient = ThemeManager.CreateSecondaryButton("Patient Demo", 120, 28);
        btnDemoPatient.Font = ThemeManager.FontSmall;
        btnDemoPatient.Location = new Point(12, 30);
        btnDemoPatient.Click += (_, _) => { _txtUsername.Text = "patient"; _txtPassword.Text = "1234"; };

        var btnDemoDentist = ThemeManager.CreateSecondaryButton("Dentist Demo", 120, 28);
        btnDemoDentist.Font = ThemeManager.FontSmall;
        btnDemoDentist.Location = new Point(142, 30);
        btnDemoDentist.Click += (_, _) => { _txtUsername.Text = "dr.ayse"; _txtPassword.Text = "1234"; };

        demoBox.Controls.AddRange([lblDemo, btnDemoPatient, btnDemoDentist]);

        formPanel.Controls.AddRange([
            lblWelcome, lblSub,
            lblUser, _txtUsername,
            lblPass, _txtPassword,
            _chkShowPassword, _lblError,
            btnLogin, lblNoAccount, lnkRegister,
            demoBox
        ]);

        Controls.Add(formPanel);
        Controls.Add(brandPanel);
    }

    private void BtnLogin_Click(object? sender, EventArgs e)
    {
        try
        {
            _lblError.Text = "";
            string username = _txtUsername.Text.Trim();
            string password = _txtPassword.Text;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                _lblError.Text = "Please enter both username and password.";
                return;
            }

            var result = AppServices.Auth.Login(username, password);
            if (!result.Success || result.Data is null)
            {
                _lblError.Text = result.Message;
                return;
            }

            Hide();
            Form nextForm = result.Data.Role == UserRole.Dentist
                ? new DentistMainForm()
                : new PatientMainForm();

            nextForm.FormClosed += (_, _) =>
            {
                if (SessionManager.IsLoggedIn)
                {
                    Close();
                }
                else
                {
                    _txtPassword.Clear();
                    Show();
                    _txtUsername.Focus();
                }
            };
            nextForm.Show();
        }
        catch (Exception ex)
        {
            _lblError.Text = $"Login error: {ex.Message}";
        }
    }
}
