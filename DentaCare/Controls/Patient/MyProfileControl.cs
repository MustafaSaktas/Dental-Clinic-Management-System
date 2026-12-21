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

    private static TextBox AddField(Panel parent, string label, ref int y, bool isPassword = false)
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
        _txtCurrentPass.Clear();
        _txtNewPass.Clear();
        _txtConfirmPass.Clear();
    }

    private void BtnSaveInfo_Click(object? sender, EventArgs e)
    {
        if (SessionManager.CurrentUser is null) return;

        if (string.IsNullOrWhiteSpace(_txtFullName.Text))
        {
            MessageBox.Show("Full name cannot be empty.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (!ValidationHelper.IsValidEmail(_txtEmail.Text))
        {
            MessageBox.Show("Please enter a valid email address.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var res = AppServices.Auth.UpdateProfile(SessionManager.CurrentUser.Id, _txtFullName.Text, _txtEmail.Text, _txtPhone.Text);
        MessageBox.Show(res.Message, res.Success ? "Saved" : "Error",
            MessageBoxButtons.OK, res.Success ? MessageBoxIcon.Information : MessageBoxIcon.Error);
        if (res.Success) _onProfileUpdated();
    }

    private void BtnChangePass_Click(object? sender, EventArgs e)
    {
        if (SessionManager.CurrentUser is null) return;

        if (!ValidationHelper.IsValidPassword(_txtNewPass.Text))
        {
            MessageBox.Show("New password must be at least 4 characters.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (_txtNewPass.Text != _txtConfirmPass.Text)
        {
            MessageBox.Show("New passwords do not match.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var res = AppServices.Auth.ChangePassword(SessionManager.CurrentUser.Id, _txtCurrentPass.Text, _txtNewPass.Text);
        MessageBox.Show(res.Message, res.Success ? "Password Updated" : "Error",
            MessageBoxButtons.OK, res.Success ? MessageBoxIcon.Information : MessageBoxIcon.Error);
        if (res.Success)
        {
            _txtCurrentPass.Clear();
            _txtNewPass.Clear();
            _txtConfirmPass.Clear();
        }
    }
}
