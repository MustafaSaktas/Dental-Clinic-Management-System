using DentaCare.Helpers;

namespace DentaCare.Forms.Auth;

public class RegisterForm : Form
{
    private readonly TextBox _txtFullName;
    private readonly TextBox _txtUsername;
    private readonly TextBox _txtEmail;
    private readonly TextBox _txtPhone;
    private readonly TextBox _txtPassword;
    private readonly TextBox _txtConfirm;
    private readonly Label _lblError;

    public string RegisteredUsername { get; private set; } = string.Empty;

    public RegisterForm()
    {
        Text = "DentaCare - Patient Registration";
        ClientSize = new Size(480, 600);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = ThemeManager.Surface;
        Font = ThemeManager.FontBody;

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 76,
            BackColor = ThemeManager.Sidebar,
            Padding = new Padding(28, 16, 28, 12)
        };
        header.Controls.Add(new Label
        {
            Text = "Create Patient Account",
            Font = ThemeManager.FontTitle,
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(26, 14)
        });
        header.Controls.Add(new Label
        {
            Text = "Dentist accounts are managed by the clinic administrator.",
            Font = ThemeManager.FontSmall,
            ForeColor = ColorTranslator.FromHtml("#BAE6FD"),
            AutoSize = true,
            Location = new Point(28, 46)
        });

        int x = 44;
        int w = 392;
        int y = 96;

        _txtFullName = AddLabeledField("Full Name *", ref y, x, w);
        _txtUsername = AddLabeledField("Username * (used to sign in)", ref y, x, w);
        _txtUsername.PlaceholderText = "e.g., ahmet12 (no spaces)";
        _txtEmail = AddLabeledField("Email Address *", ref y, x, w);
        _txtPhone = AddLabeledField("Phone Number", ref y, x, w);
        _txtPassword = AddLabeledField("Password *", ref y, x, w, isPassword: true);
        _txtConfirm = AddLabeledField("Confirm Password *", ref y, x, w, isPassword: true);

        _lblError = new Label
        {
            Text = "",
            Font = ThemeManager.FontSmall,
            ForeColor = ThemeManager.Danger,
            Location = new Point(x, y),
            Size = new Size(w, 26)
        };
        y += 30;

        var btnCreate = ThemeManager.CreatePrimaryButton("Create Account", w, 40);
        btnCreate.Location = new Point(x, y);
        btnCreate.Click += BtnCreate_Click;
        AcceptButton = btnCreate;

        var btnCancel = ThemeManager.CreateSecondaryButton("Cancel", w, 34);
        btnCancel.Location = new Point(x, y + 48);
        btnCancel.Click += (_, _) => Close();

        Controls.AddRange([header, _lblError, btnCreate, btnCancel]);
    }

    private TextBox AddLabeledField(string label, ref int y, int x, int width, bool isPassword = false)
    {
        Controls.Add(new Label
        {
            Text = label,
            Font = ThemeManager.FontBodyBold,
            ForeColor = ThemeManager.TextPrimary,
            Location = new Point(x, y),
            AutoSize = true
        });
        y += 22;

        var txt = ThemeManager.CreateInputTextBox(isPassword);
        txt.Location = new Point(x, y);
        txt.Width = width;
        Controls.Add(txt);
        y += 38;
        return txt;
    }

    private void BtnCreate_Click(object? sender, EventArgs e)
    {
        try
        {
            _lblError.Text = "";
            string fullName = _txtFullName.Text.Trim();
            string username = _txtUsername.Text.Trim();
            string email = _txtEmail.Text.Trim();
            string phone = _txtPhone.Text.Trim();
            string password = _txtPassword.Text;
            string confirm = _txtConfirm.Text;

            if (string.IsNullOrWhiteSpace(fullName))
            {
                _lblError.Text = "Full name is required.";
                return;
            }
            if (!ValidationHelper.IsValidUsername(username))
            {
                _lblError.Text = "Username must be at least 3 characters with no spaces.";
                return;
            }
            if (!ValidationHelper.IsValidEmail(email))
            {
                _lblError.Text = "Please enter a valid email address.";
                return;
            }
            if (!ValidationHelper.IsValidPhone(phone))
            {
                _lblError.Text = "Please enter a valid phone number.";
                return;
            }
            if (!ValidationHelper.IsValidPassword(password))
            {
                _lblError.Text = "Password must be at least 4 characters.";
                return;
            }
            if (password != confirm)
            {
                _lblError.Text = "Passwords do not match.";
                return;
            }

            var result = AppServices.Auth.RegisterPatient(username, password, fullName, email, phone);
            if (!result.Success)
            {
                _lblError.Text = result.Message;
                return;
            }

            RegisteredUsername = username;
            DialogResult = DialogResult.OK;
            Close();
            NotificationHelper.ShowSuccess(Owner, result.Message, "Account Created");
        }
        catch (Exception ex)
        {
            _lblError.Text = $"Registration error: {ex.Message}";
        }
    }
}
