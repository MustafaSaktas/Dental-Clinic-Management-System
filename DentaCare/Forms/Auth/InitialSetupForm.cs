using DentaCare.Data;
using DentaCare.Helpers;

namespace DentaCare.Forms.Auth;

internal sealed class InitialSetupForm : Form
{
    private readonly DatabaseSeeder seeder;
    private readonly List<(string Username, TextBox Password, TextBox Confirm)> fields = [];
    private readonly Label error = new() { ForeColor = ThemeManager.Danger };

    public InitialSetupForm(DatabaseSeeder seeder, IReadOnlyList<DatabaseSeeder.Dentist> missing)
    {
        this.seeder = seeder;
        Text = "DentaCare - Initial Clinic Setup";
        ThemeManager.ApplyAppIcon(this);
        Font = ThemeManager.FontBody;
        BackColor = ThemeManager.Surface;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Controls.Add(new Label
        {
            Text = "Initial Clinic Setup",
            Font = ThemeManager.FontTitle,
            ForeColor = Color.White,
            BackColor = ThemeManager.Sidebar,
            Dock = DockStyle.Top,
            Height = 64,
            Padding = new Padding(24, 12, 0, 0)
        });
        AddLabel("Clinic administrator only. Set a password of at least 8 characters per account.", 28, 78);

        int y = 120;
        foreach (var dentist in missing)
        {
            var name = AddLabel(dentist.FullName, 28, y);
            name.Font = ThemeManager.FontHeading;
            name.ForeColor = ThemeManager.Primary;
            var details = AddLabel("", 28, y + 30);
            Language.Bind(details, () => Language.Format("Username: {0}     Specialty: {1}",
                dentist.Username, Language.Text(dentist.Specialty)));
            var password = AddPassword("Password", 28, y + 62);
            var confirm = AddPassword("Confirm password", 302, y + 62);
            fields.Add((dentist.Username, password, confirm));
            y += 144;
        }

        var show = new CheckBox { Text = "Show passwords", AutoSize = true, Location = new Point(28, y) };
        show.CheckedChanged += (_, _) =>
        {
            foreach (var field in fields)
            {
                field.Password.UseSystemPasswordChar = !show.Checked;
                field.Confirm.UseSystemPasswordChar = !show.Checked;
            }
        };
        error.SetBounds(28, y + 32, 524, 48);
        var exit = ThemeManager.CreateSecondaryButton("Exit", 110);
        exit.Location = new Point(28, y + 86);
        exit.DialogResult = DialogResult.Cancel;
        var complete = ThemeManager.CreatePrimaryButton("Complete Setup", 180);
        complete.Location = new Point(372, y + 86);
        complete.Click += CompleteSetup;
        Controls.AddRange([show, error, exit, complete]);
        AcceptButton = complete;
        CancelButton = exit;
        ClientSize = new Size(580, y + 150);
        Language.AddSelector(this, this, new Point(480, y - 2));
        Language.Apply(this);
    }

    private Label AddLabel(string text, int x, int y)
    {
        var label = new Label
        {
            Text = text, AutoSize = true, Location = new Point(x, y), ForeColor = ThemeManager.TextPrimary
        };
        Controls.Add(label);
        return label;
    }

    private TextBox AddPassword(string title, int x, int y)
    {
        AddLabel(title, x, y);
        var input = ThemeManager.CreateInputTextBox(isPassword: true);
        input.SetBounds(x, y + 24, 250, 28);
        Controls.Add(input);
        return input;
    }

    private void CompleteSetup(object? sender, EventArgs e)
    {
        var passwords = new Dictionary<string, string>();
        foreach (var field in fields)
        {
            string password = field.Password.Text;
            if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            {
                Language.Bind(error, () => Language.Format("Enter at least 8 characters for {0}.", field.Username));
                field.Password.Focus();
                return;
            }
            if (password != field.Confirm.Text)
            {
                Language.Bind(error, () => Language.Format("Passwords do not match for {0}.", field.Username));
                field.Confirm.Focus();
                return;
            }
            passwords.Add(field.Username, password);
        }

        try
        {
            seeder.CompleteSetup(passwords);
            DialogResult = DialogResult.OK;
        }
        catch (DatabaseSeeder.SetupException ex)
        {
            Language.Set(error, ex.Message);
        }
        catch (Microsoft.Data.Sqlite.SqliteException)
        {
            Language.Set(error, "Setup could not be saved. Check database access and try again.");
        }
    }
}
