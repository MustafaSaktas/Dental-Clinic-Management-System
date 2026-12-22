using DentaCare.Controls.Patient;
using DentaCare.Controls.Shared;
using DentaCare.Controls.Dentist;
using DentaCare.Helpers;
using DentaCare.Models;
using DentaCare.Repositories;
using Microsoft.Data.Sqlite;
using System.Reflection;
using static DentaCare.Helpers.AppServices;
static class RegistrationTests
{
    static T Field<T>(object c, string n) => (T)c.GetType().GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(c);
    static void Check(bool ok, string name) { if (!ok) throw new Exception(name); Console.WriteLine("PASS " + name); }
    public static void Run()
    {
        ApplicationConfiguration.Initialize(); Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        Func<SqliteConnection> factory = () => new(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false, ForeignKeys = true }.ConnectionString);
        try
        {
            var asm = typeof(AppServices).Assembly;
            asm.GetType("DentaCare.Data.DatabaseInitializer").GetMethod("Initialize", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { factory });
            string pw = Guid.NewGuid().ToString();
            var seed = asm.GetType("DentaCare.Data.DatabaseSeeder");
            seed.GetMethod("CompleteSetup").Invoke(Activator.CreateInstance(seed, new object[] { factory }), new object[] { new Dictionary<string, string> { { "kaankuyucak", pw }, { "aysenuratmaca", pw } } });
            asm.GetType("DentaCare.Program").GetMethod("InitializeServices", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { factory });
            int p = Auth.RegisterPatient("test.user", pw, "Sample User", "a@example.invalid", "").Data.Id;
            int q = Auth.RegisterPatient("test.other", pw, "Private Name", "b@example.invalid", "").Data.Id;
            var users = new UserRepository(factory);
            using var f = new DentaCare.Forms.Auth.RegisterForm();
            f.StartPosition = FormStartPosition.CenterScreen;
            f.Show();
            Application.DoEvents();
            TextBox Box(string n) => Field<TextBox>(f, "_txt" + n);
            var pass = Box("Password"); var confirm = Box("Confirm");
            var user = Box("Username");
            var status = Field<Label>(f, "_lblUsernameStatus");
            var create = Field<Button>(f, "_btnCreate");
            var buttons = f.Controls.OfType<Button>().Where(x => x.Text == "Show").OrderBy(x => x.Top).ToArray();
            var b = buttons[0]; var c = buttons[1];
            Check(pass.UseSystemPasswordChar, "initial password");
            Check(confirm.UseSystemPasswordChar, "initial confirm");
            Check(buttons.Length == 2 && f.AcceptButton == create && buttons.All(x => x.DialogResult == DialogResult.None), "submit wiring");
            user.Text = "ab"; Check(!create.Enabled, "invalid disabled");
            user.Text = "TEST.USER"; Check(!create.Enabled && status.Text.Contains("taken"), "duplicate disabled");
            Check(status.Text.Contains("TEST.USER1") && status.Text.Contains("TEST.USER2"), "suggestions");
            user.Text = "new.test"; Check(create.Enabled && status.Text.Contains("available"), "available enabled");
            Box("FullName").Text = "Örnek Hasta"; Box("Email").Text = "sample@example.invalid";
            var error = Field<Label>(f, "_lblError");
            foreach (string invalid in new[] { "", new string(' ', 8), pw[..4], pw[..7] })
            {
                pass.Text = confirm.Text = invalid;
                create.PerformClick();
                var result = Auth.RegisterPatient(user.Text, invalid, "Test User", "user@example.org", "");
                Check(!result.Success && result.Message == "Password must be at least 8 characters long." &&
                    error.Text == result.Message && f.Visible && users.GetByUsername(user.Text) == null,
                    "registration UI and service reject invalid password");
            }
            var language = asm.GetType("DentaCare.Helpers.Language");
            using (var login = new DentaCare.Forms.Auth.LoginForm())
            {
                login.Show();
                var options = login.Controls.Find("languageSelector", true).Single().Controls.OfType<Button>();
                foreach (string code in new[] { "TR", "ENG" })
                {
                    options.Single(x => x.Text == code).PerformClick();
                    language.GetMethod("Apply").Invoke(null, new object[] { f });
                    string expected = code == "TR" ? "Şifre en az 8 karakter uzunluğunda olmalıdır."
                        : "Password must be at least 8 characters long.";
                    Check(error.Text == expected && pass.Text == pw[..7] && confirm.Text == pass.Text &&
                        user.Text == "new.test" && create.Enabled, "registration language " + code);
                }
            }
            pass.Text = pw; confirm.Text = pw + "!";
            int clicks = 0; create.Click += (_, _) => clicks++;
            b.PerformClick(); Check(!pass.UseSystemPasswordChar && confirm.UseSystemPasswordChar && b.Text == "Hide", "show first");
            b.PerformClick(); Check(pass.UseSystemPasswordChar && b.Text == "Show", "hide first");
            c.PerformClick(); Check(pass.UseSystemPasswordChar && !confirm.UseSystemPasswordChar && c.Text == "Hide", "show second");
            b.PerformClick(); Check(!pass.UseSystemPasswordChar && !confirm.UseSystemPasswordChar, "show both");
            c.PerformClick(); Check(confirm.UseSystemPasswordChar && !pass.UseSystemPasswordChar && c.Text == "Show", "hide second");
            b.PerformClick(); Check(pass.Text == pw && confirm.Text == pw + "!", "content preserved");
            create.PerformClick(); Check(Field<Label>(f, "_lblError").Text.Contains("match") && users.GetByUsername(user.Text) == null, "mismatch");
            confirm.Text = pw;
            b.PerformClick(); b.PerformClick(); c.PerformClick(); c.PerformClick();
            Check(clicks == 1 && f.Visible && users.GetByUsername(user.Text) == null, "no implicit submit");
            pass.Clear(); confirm.Clear();
            foreach (int width in new[] { 480, 540, 600 })
            {
                f.ClientSize = new Size(width, 620); Application.DoEvents();
                Check(b.Top == pass.Top && c.Top == confirm.Top && b.Height == pass.Height && c.Height == confirm.Height && b.Right == user.Right && c.Right == user.Right && pass.Right < b.Left && confirm.Right < c.Left && c.Bottom < create.Top && f.ClientRectangle.Contains(c.Bounds), "alignment " + width);
                if (width == 480) { using var pic = new Bitmap(width, 620); f.DrawToBitmap(pic, f.ClientRectangle); pic.Save(Path.Combine(AppContext.BaseDirectory, "form.png")); }
            }
            pass.Text = confirm.Text = pw[..8];
            create.PerformClick();
            Check(f.RegisteredUsername == "new.test" && users.GetByUsername("new.test") != null, "create matched");
            Check(Auth.Login("new.test", pw[..8]).Success, "eight character registration");
            using var reopened = new DentaCare.Forms.Auth.RegisterForm();
            Check(new[] { "_txtPassword", "_txtConfirm" }.All(n => Field<TextBox>(reopened, n).UseSystemPasswordChar && Field<TextBox>(reopened, n).Text == ""), "reopen");
        }
        finally { File.Delete(path); }
    }
}
