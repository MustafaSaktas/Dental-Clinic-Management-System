using DentaCare.Helpers;

namespace DentaCare.Forms.Auth;

public class RegisterForm : Form
{
    private readonly TextBox _txtFullName;
    private readonly TextBox _txtUsername;
    private readonly Label _lblUsernameStatus;
    private readonly TextBox _txtEmail;
    private readonly TextBox _txtPhone;
    private readonly TextBox _txtPassword;
    private readonly TextBox _txtConfirm;
    private readonly Label _lblError;
    private readonly Button _btnCreate;

    public string RegisteredUsername { get; private set; } = string.Empty;

    public RegisterForm()
    {
        Text = "DentaCare - Patient Registration";
        ThemeManager.ApplyAppIcon(this);
        ClientSize = new Size(480, 620);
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
        int y = 92;

        _txtFullName = AddLabeledField("Full Name *", ref y, x, w);
        _txtFullName.PlaceholderText = "e.g., Ahmet Yilmaz";

        _txtUsername = AddLabeledField("Username * (unique, used to sign in)", ref y, x, w);
        _txtUsername.PlaceholderText = "e.g., ahmet.yilmaz or ahmet12";
        _txtUsername.MaxLength = 20;
        _lblUsernameStatus = new Label
        {
            Text = "3–20 characters: letters, numbers, '.', '_', '-' (no spaces).",
            Font = ThemeManager.FontSmall,
            ForeColor = ThemeManager.TextMuted,
            Location = new Point(x, y - 10),
            Size = new Size(w, 20)
        };
        Controls.Add(_lblUsernameStatus);
        y += 14;
        _txtUsername.TextChanged += (_, _) =>
        {
            try
            {
                CheckUsernameAvailability();
            }
            catch (Exception ex) when (ex is Microsoft.Data.Sqlite.SqliteException or IOException or UnauthorizedAccessException)
            {
                _lblUsernameStatus.ForeColor = ThemeManager.Danger;
                Language.Set(_lblUsernameStatus, "Cannot check username. Please try again.");
                SetCreateButtonEnabled(false);
            }
        };

        _txtEmail = AddLabeledField("Email Address *", ref y, x, w);
        _txtPhone = AddLabeledField("Phone Number", ref y, x, w);
        ThemeManager.ConfigurePhoneInput(_txtPhone);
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

        _btnCreate = ThemeManager.CreatePrimaryButton("Create Account", w, 40);
        _btnCreate.Location = new Point(x, y);
        _btnCreate.Click += BtnCreate_Click;
        AcceptButton = _btnCreate;

        var btnCancel = ThemeManager.CreateSecondaryButton("Cancel", w, 34);
        btnCancel.Location = new Point(x, y + 48);
        btnCancel.Click += (_, _) => Close();

        Controls.AddRange([header, _lblError, _btnCreate, btnCancel]);
        Language.Apply(this);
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
        if (isPassword)
        {
            var toggle = ThemeManager.CreateSecondaryButton("Show", 72, txt.Height);
            toggle.Font = ThemeManager.FontSmall;
            Language.Bind(toggle, () =>
            {
                toggle.AccessibleName = Language.Format("Toggle {0} visibility", Language.Text(label.TrimEnd(' ', '*')));
                return Language.Text(txt.UseSystemPasswordChar ? "Show" : "Hide");
            });
            txt.Width = width - toggle.Width - 8;
            toggle.Location = new Point(txt.Right + 8, txt.Top);
            toggle.Click += (_, _) =>
            {
                txt.UseSystemPasswordChar = !txt.UseSystemPasswordChar;
                Language.Apply(toggle);
            };
            Controls.Add(toggle);
        }
        y += 38;
        return txt;
    }

    private void CheckUsernameAvailability()
    {
        string username = _txtUsername.Text.Trim();

        if (string.IsNullOrEmpty(username))
        {
            _lblUsernameStatus.ForeColor = ThemeManager.TextMuted;
            Language.Set(_lblUsernameStatus, "3–20 characters: letters, numbers, '.', '_', '-' (no spaces).");
            SetCreateButtonEnabled(true);
            return;
        }

        if (!ValidationHelper.IsValidUsername(username))
        {
            _lblUsernameStatus.ForeColor = ThemeManager.Danger;
            Language.Set(_lblUsernameStatus, "✕ Use 3–20 chars: letters, numbers, '.', '_', '-' only (no spaces).");
            SetCreateButtonEnabled(false);
            return;
        }

        if (!AppServices.Auth.IsUsernameAvailable(username))
        {
            var suggestions = SuggestAvailableUsernames(username);
            string suggestionText = suggestions.Count > 0 ? Language.Format(" Try: {0}", string.Join(", ", suggestions)) : "";
            _lblUsernameStatus.ForeColor = ThemeManager.Danger;
            Language.Set(_lblUsernameStatus, Language.Format("✕ Username is already taken.{0}", suggestionText));
            SetCreateButtonEnabled(false);
            return;
        }

        _lblUsernameStatus.ForeColor = ThemeManager.Success;
        Language.Set(_lblUsernameStatus, "✓ Username is available.");
        SetCreateButtonEnabled(true);
    }

    private static List<string> SuggestAvailableUsernames(string baseUsername)
    {
        var suggestions = new List<string>();
        string cleanBase = baseUsername.Length > 17 ? baseUsername[..17] : baseUsername;

        for (int suffix = 1; suffix <= 99 && suggestions.Count < 2; suffix++)
        {
            string candidate = $"{cleanBase}{suffix}";
            if (candidate.Length <= 20 && AppServices.Auth.IsUsernameAvailable(candidate))
                suggestions.Add(candidate);
        }

        return suggestions;
    }

    private void SetCreateButtonEnabled(bool enabled)
    {
        _btnCreate.Enabled = enabled;
        _btnCreate.BackColor = enabled ? ThemeManager.Primary : ColorTranslator.FromHtml("#94A3B8");
    }

    private void BtnCreate_Click(object? sender, EventArgs e)
    {
        try
        {
            Language.Set(_lblError, "");
            string fullName = string.Join(" ", _txtFullName.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            string username = _txtUsername.Text.Trim();
            string email = _txtEmail.Text.Trim();
            string phone = _txtPhone.Text.Trim();
            string password = _txtPassword.Text;
            string confirm = _txtConfirm.Text;

            if (!ValidationHelper.IsValidFullName(fullName))
            {
                Language.Set(_lblError, ValidationHelper.NameError);
                _txtFullName.Focus();
                return;
            }
            if (!ValidationHelper.IsValidUsername(username))
            {
                Language.Set(_lblError, "Username must be 3–20 chars (letters, numbers, '.', '_', '-').");
                _txtUsername.Focus();
                return;
            }
            if (!AppServices.Auth.IsUsernameAvailable(username))
            {
                CheckUsernameAvailability();
                Language.Set(_lblError, "This username is already taken. Please choose another one.");
                _txtUsername.Focus();
                return;
            }
            if (!ValidationHelper.IsValidEmail(email))
            {
                Language.Set(_lblError, "Please enter a valid email address.");
                _txtEmail.Focus();
                return;
            }
            if (!ValidationHelper.IsValidPhone(phone))
            {
                Language.Set(_lblError, ValidationHelper.PhoneError);
                _txtPhone.Focus();
                return;
            }
            if (!ValidationHelper.IsValidPassword(password))
            {
                Language.Set(_lblError, "Password must be at least 4 characters.");
                _txtPassword.Focus();
                return;
            }
            if (password != confirm)
            {
                Language.Set(_lblError, "Passwords do not match.");
                _txtConfirm.Focus();
                return;
            }

            var result = AppServices.Auth.RegisterPatient(username, password, fullName, email, phone);
            if (!result.Success)
            {
                CheckUsernameAvailability();
                Language.Set(_lblError, result.Message);
                return;
            }

            RegisteredUsername = username;
            DialogResult = DialogResult.OK;
            Close();
            NotificationHelper.ShowSuccess(Owner, result.Message, "Account Created");
        }
        catch (Exception)
        {
            Language.Set(_lblError, "Unable to register. Check database access and try again.");
        }
    }
}
