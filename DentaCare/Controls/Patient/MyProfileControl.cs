using DentaCare.Helpers;

namespace DentaCare.Controls.Patient;

public class MyProfileControl : UserControl
{
    private readonly TextBox _txtFullName;
    private readonly TextBox _txtEmail;
    private readonly TextBox _txtPhone;
    private readonly TextBox _txtCurrentPass;
    private readonly TextBox _txtNewPass;
    private readonly TextBox _txtConfirmPass;
    private readonly List<(TextBox Input, Button Toggle)> _passwordFields = [];
    private readonly Action _onProfileUpdated;

    public MyProfileControl(Action onProfileUpdated)
    {
        _onProfileUpdated = onProfileUpdated;
        BackColor = ThemeManager.Background;
        Font = ThemeManager.FontBody;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        // Personal info card
        var infoCard = ThemeManager.CreateCard(new Padding(24));
        infoCard.Dock = DockStyle.Fill;
        infoCard.Margin = new Padding(0, 0, 12, 0);

        int y = 24;
        infoCard.Controls.Add(new Label
        {
            Text = "Personal Information",
            Font = ThemeManager.FontHeading,
            ForeColor = ThemeManager.TextPrimary,
            Location = new Point(24, y),
            AutoSize = true
        });
        y += 46;

        _txtFullName = AddField(infoCard, "Full Name", ref y);
        _txtEmail = AddField(infoCard, "Email Address", ref y);
        _txtPhone = AddField(infoCard, "Phone Number", ref y);
        ThemeManager.ConfigurePhoneInput(_txtPhone);

        var btnSaveInfo = ThemeManager.CreatePrimaryButton("Save Profile", 160, 38);
        btnSaveInfo.Location = new Point(24, y + 12);
        btnSaveInfo.Click += BtnSaveInfo_Click;
        infoCard.Controls.Add(btnSaveInfo);

        // Password card
        var passCard = ThemeManager.CreateCard(new Padding(24));
        passCard.Dock = DockStyle.Fill;
        passCard.Margin = new Padding(12, 0, 0, 0);

        int py = 24;
        passCard.Controls.Add(new Label
        {
            Text = "Change Password",
            Font = ThemeManager.FontHeading,
            ForeColor = ThemeManager.TextPrimary,
            Location = new Point(24, py),
            AutoSize = true
        });
        py += 46;

        _txtCurrentPass = AddField(passCard, "Current Password", ref py, true);
        _txtNewPass = AddField(passCard, "New Password", ref py, true);
        _txtConfirmPass = AddField(passCard, "Confirm New Password", ref py, true);

        var btnChangePass = ThemeManager.CreatePrimaryButton("Update Password", 160, 38);
        btnChangePass.Location = new Point(24, py + 12);
        btnChangePass.Click += BtnChangePass_Click;
        passCard.Controls.Add(btnChangePass);

        layout.Controls.Add(infoCard, 0, 0);
        layout.Controls.Add(passCard, 1, 0);
        Controls.Add(layout);
    }

    private TextBox AddField(Panel parent, string label, ref int y, bool isPassword = false)
    {
        parent.Controls.Add(new Label
        {
            Text = label,
            Font = ThemeManager.FontBodyBold,
            ForeColor = ThemeManager.TextPrimary,
            Location = new Point(24, y),
            AutoSize = true
        });
        y += 24;

        var txt = ThemeManager.CreateInputTextBox(isPassword);
        txt.Location = new Point(24, y);
        txt.Width = 340;
        parent.Controls.Add(txt);
        if (isPassword)
        {
            var toggle = ThemeManager.CreateSecondaryButton("Show", 72, txt.Height);
            toggle.Font = ThemeManager.FontSmall;
            Language.Bind(toggle, () =>
            {
                toggle.AccessibleName = Language.Format("Toggle {0} visibility", Language.Text(label.TrimEnd(' ', '*')));
                return Language.Text(txt.UseSystemPasswordChar ? "Show" : "Hide");
            });
            toggle.Click += (_, _) =>
            {
                txt.UseSystemPasswordChar = !txt.UseSystemPasswordChar;
                Language.Apply(toggle);
            };
            parent.Controls.Add(toggle);
            _passwordFields.Add((txt, toggle));

            void FitPasswordField()
            {
                int width = Math.Min(340, parent.ClientSize.Width - 48);
                txt.Width = Math.Max(60, width - toggle.Width - 8);
                toggle.Location = new Point(txt.Right + 8, txt.Top);
            }
            parent.Resize += (_, _) => FitPasswordField();
            FitPasswordField();
        }
        y += 46;
        return txt;
    }

    public void RefreshData()
    {
        var user = SessionManager.CurrentUser;
        if (user is null) return;

        _txtFullName.Text = user.FullName;
        _txtEmail.Text = user.Email;
        _txtPhone.Text = user.Phone;
        ClearPasswords();
    }

    private void ClearPasswords()
    {
        foreach (var (input, toggle) in _passwordFields)
        {
            input.Clear();
            input.UseSystemPasswordChar = true;
            Language.Apply(toggle);
        }
    }

    private void BtnSaveInfo_Click(object? sender, EventArgs e)
    {
        if (SessionManager.CurrentUser is null) return;

        if (!ValidationHelper.IsValidFullName(_txtFullName.Text))
        {
            NotificationHelper.ShowWarning(this, ValidationHelper.NameError, "Validation");
            return;
        }
        if (!ValidationHelper.IsValidEmail(_txtEmail.Text))
        {
            NotificationHelper.ShowWarning(this, "Please enter a valid email address.", "Validation");
            return;
        }

        if (!ValidationHelper.IsValidPhone(_txtPhone.Text))
        {
            NotificationHelper.ShowWarning(this, ValidationHelper.PhoneError, "Validation");
            _txtPhone.Focus();
            return;
        }

        var res = AppServices.Auth.UpdateProfile(SessionManager.CurrentUser.Id, _txtFullName.Text, _txtEmail.Text, _txtPhone.Text);
        NotificationHelper.ShowResult(this, res.Success, res.Message, "Profile Saved", "Error");
        if (res.Success) _onProfileUpdated();
    }

    private void BtnChangePass_Click(object? sender, EventArgs e)
    {
        if (SessionManager.CurrentUser is null) return;

        if (string.IsNullOrWhiteSpace(_txtCurrentPass.Text))
        {
            NotificationHelper.ShowWarning(this, "Enter your current password.", "Validation");
            return;
        }
        if (!ValidationHelper.IsValidPassword(_txtNewPass.Text))
        {
            NotificationHelper.ShowWarning(this, "New password must be at least 4 characters.", "Validation");
            return;
        }
        if (_txtNewPass.Text != _txtConfirmPass.Text)
        {
            NotificationHelper.ShowWarning(this, "New passwords do not match.", "Validation");
            return;
        }

        var res = AppServices.Auth.ChangePassword(SessionManager.CurrentUser.Id, _txtCurrentPass.Text, _txtNewPass.Text);
        NotificationHelper.ShowResult(this, res.Success, res.Message, "Password Updated", "Error");
        if (res.Success)
            ClearPasswords();
    }
}
