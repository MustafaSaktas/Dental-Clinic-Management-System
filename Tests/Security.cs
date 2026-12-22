using System.Globalization;
using System.Diagnostics;
using System.Reflection;
using DentaCare.Controls.Dentist;
using DentaCare.Forms.Auth;
using DentaCare.Helpers;
using DentaCare.Models;
using DentaCare.Repositories;
using DentaCare.Services;
using Microsoft.Data.Sqlite;

static class SecurityTests
{
    static void Check(bool ok, string label)
    {
        if (!ok) throw new Exception(label);
        Console.WriteLine("PASS " + label);
    }

    static SqliteConnection Connection(string path, SqliteOpenMode mode = SqliteOpenMode.ReadWriteCreate) =>
        new(new SqliteConnectionStringBuilder
        {
            DataSource = path, ForeignKeys = true, Pooling = false, DefaultTimeout = 1, Mode = mode
        }.ConnectionString);

    public static void Run()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        var dir = Directory.CreateTempSubdirectory("DentaSecurity-");
        string path = Path.Combine(dir.FullName, "test.db");
        Func<SqliteConnection> factory = () => Connection(path);
        using var log = new StringWriter();
        using var listener = new TextWriterTraceListener(log);
        Trace.Listeners.Add(listener);
        try
        {
            var assembly = typeof(AppServices).Assembly;
            assembly.GetType("DentaCare.Data.DatabaseInitializer")
                .GetMethod("Initialize", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { factory });
            var seed = assembly.GetType("DentaCare.Data.DatabaseSeeder");
            string password = Guid.NewGuid().ToString();
            seed.GetMethod("CompleteSetup").Invoke(Activator.CreateInstance(seed, factory),
                new object[] { new Dictionary<string, string>
                {
                    ["kaankuyucak"] = password, ["aysenuratmaca"] = password
                } });
            assembly.GetType("DentaCare.Program").GetMethod("InitializeServices", BindingFlags.NonPublic | BindingFlags.Static)
                .Invoke(null, new object[] { factory });
            var users = new UserRepository(factory);
            var auth = new AuthService(users);
            int p = auth.RegisterPatient("sample.one", password, "Çağla O'Neil", "a@example.org", "").Data.Id;
            int q = auth.RegisterPatient("sample.two", password, "Test İki", "b@example.org", "").Data.Id;
            string first = users.GetById(p).PasswordHash, second = users.GetById(q).PasswordHash;
            Check(first.Split(':')[1] != second.Split(':')[1] && first.Split(':')[2] != second.Split(':')[2]
                && PasswordHelper.VerifyPassword(password, second), "independent salts and hashes");
            Check(File.ReadAllBytes(path).AsSpan().IndexOf(System.Text.Encoding.UTF8.GetBytes(password)) < 0, "no plaintext in db");
            foreach (string bad in new[] { null, "", "bad", "1:" + first, first[..^1] + "Z", first + ":" })
                Check(!PasswordHelper.VerifyPassword(password, bad), "malformed hash rejected");

            var denied = auth.Login("sample.one", "incorrect");
            foreach (string name in new[] { "", "   ", "no.account", "O'Neil; --" })
            {
                var attempt = auth.Login(name, password);
                Check(!denied.Success && !attempt.Success && attempt.Message == denied.Message, "generic login rejection");
            }
            foreach (string value in new[] { "", "   " })
                Check(!auth.Login("sample.one", value).Success, "blank password");
            const string input = "O'Neil \"; --";
            Check(!auth.RegisterPatient(input, password, "Test Test", "a@example.org", "").Success &&
                !auth.IsUsernameAvailable(new string('a', 8192)), "invalid and oversized username");
            var session = auth.Login("SAMPLE.ONE", password);
            Check(session.Success && session.Data.PasswordHash == "" && SessionManager.CurrentUser.Id == p, "clean session");
            Check(!auth.UpdateProfile(q, "Other Person", "a@example.org", "").Success &&
                !auth.ChangePassword(q, password, Guid.NewGuid().ToString()).Success &&
                users.GetById(q).PasswordHash == second && users.GetById(q).FullName == "Test İki", "foreign account blocked");
            Check(!auth.ChangePassword(p, "incorrect", password).Success && users.GetById(p).PasswordHash == first,
                "wrong current password retains hash");
            Check(!auth.UpdateProfile(p, input, "a@example.org", "").Success &&
                !auth.UpdateProfile(p, "Test Name", input, "").Success &&
                !auth.UpdateProfile(p, "Test Name", "a@example.org", input).Success &&
                users.GetById(p).FullName == "Çağla O'Neil", "literal profile fields");
            Check(!auth.Login("no.account", password).Success && !SessionManager.IsLoggedIn, "failed login clears session");
            Race(factory, p, q, users.GetByUsername("kaankuyucak").Id);
            DatabaseErrors(dir.FullName, path, auth, password);
            using var db = factory();
            db.Open();
            using var edit = db.CreateCommand();
            edit.Parameters.AddWithValue("$id", q);
            edit.CommandText = "UPDATE Users SET IsActive = 0 WHERE Id = $id";
            edit.ExecuteNonQuery();
            Check(!auth.Login("sample.two", password).Success && !SessionManager.IsLoggedIn, "inactive account denied");
            edit.CommandText = "UPDATE Users SET IsActive = 1, PasswordHash = 'invalid' WHERE Id = $id";
            edit.ExecuteNonQuery();
            var corrupt = auth.Login("sample.two", password);
            Check(!corrupt.Success && corrupt.Message == denied.Message && !SessionManager.IsLoggedIn,
                "damaged stored hash fails safely");
            listener.Flush();
            Check(new[] { password, first, second }.All(s => !log.ToString().Contains(s)), "credentials absent from Trace");
            CsvFields();
        }
        finally
        {
            Trace.Listeners.Remove(listener);
            SessionManager.Clear();
            dir.Delete(recursive: true);
        }
    }

    static void Race(Func<SqliteConnection> factory, int p, int q, int dentist)
    {
        var start = DateTime.Today.AddDays(3).AddHours(12);
        var slots = new AvailabilityRepository(factory);
        int slot = slots.AddSlot(dentist, start, start.AddHours(1)).Value;
        // Two independent connections, without changing the shared UI session.
        using var gate = new Barrier(2);
        Task<Appointment> Book(int id) => Task.Run(() =>
        {
            if (!gate.SignalAndWait(TimeSpan.FromSeconds(10))) throw new TimeoutException();
            return new AppointmentRepository(factory).Save(id, slot, "Visit");
        });
        var results = Task.WhenAll(Book(p), Book(q)).GetAwaiter().GetResult();
        var repo = new AppointmentRepository(factory);
        Check(results.Count(x => x != null) == 1 && repo.GetForDentist(dentist).Single().SlotId == slot,
            "concurrent bookings one winner");
        Check(!slots.DeleteSlot(slot, dentist), "concurrent winner retained");
        var winner = results.Single(x => x != null);
        int other = winner.PatientId == p ? q : p;
        Check(repo.ChangeStatus(winner.Id, winner.PatientId, AppointmentStatus.Cancelled) &&
            repo.Save(other, slot, "Second visit") != null, "rebook after cancellation");
        var second = repo.GetForPatient(other).Single();
        Check(repo.ChangeStatus(second.Id, dentist, AppointmentStatus.Rejected) &&
            repo.Save(winner.PatientId, slot, "Third visit") != null &&
            repo.GetForDentist(dentist).Count == 3, "rebook after rejection retains history");
    }

    static void DatabaseErrors(string folder, string path, AuthService auth, string password)
    {
        void Reject(string file, string label)
        {
            var service = new AuthService(new UserRepository(() => Connection(file)));
            var result = service.Login("sample.one", password);
            Check(!result.Success && result.Message == "Unable to access account data. Please try again."
                && !SessionManager.IsLoggedIn, label);
        }
        Reject(Path.Combine(folder, "missing", "bad.db"), "missing directory");
        var broken = Path.Combine(folder, "broken.db");
        File.WriteAllText(broken, new string('x', 4096));
        Reject(broken, "invalid database");
        var readOnly = new AuthService(new UserRepository(() => Connection(path, SqliteOpenMode.ReadOnly)));
        var result = readOnly.RegisterPatient("readonly", password, "Test Name", "a@example.org", "");
        Check(!result.Success && !result.Message.Contains(folder) && auth.IsUsernameAvailable("readonly"), "read only write rejected");
        using (var db = Connection(path))
        {
            db.Open();
            using var cmd = db.CreateCommand();
            cmd.CommandText = "BEGIN EXCLUSIVE";
            cmd.ExecuteNonQuery();
            Reject(path, "locked database");
            CheckLoginForm(folder, password);
            cmd.CommandText = "ROLLBACK";
            cmd.ExecuteNonQuery();
        }
        Check(auth.Login("sample.one", password).Success, "recovery after database errors");
    }

    static void CheckLoginForm(string folder, string password)
    {
        var language = typeof(AppServices).Assembly.GetType("DentaCare.Helpers.Language");
        language.GetMethod("Load").Invoke(null, new object[] { Path.Combine(folder, "language.txt") });
        using var form = new LoginForm();
        form.Show();
        T Field<T>(string name) => (T)typeof(LoginForm).GetField(name,
            BindingFlags.NonPublic | BindingFlags.Instance).GetValue(form);
        var input = Field<TextBox>("_txtPassword");
        var error = Field<Label>("_lblError");
        Field<TextBox>("_txtUsername").Text = "sample.one";
        form.AcceptButton.PerformClick();
        Check(error.Text == "Please enter both username and password.", "English validation");
        var selector = form.Controls.Find("languageSelector", true).Single();
        selector.Controls.OfType<Button>().Single(b => b.Text == "TR").PerformClick();
        Check(error.Text == "Kullanıcı adınızı ve şifrenizi girin.", "Turkish validation");
        input.Text = password;
        form.AcceptButton.PerformClick();
        Check(input.UseSystemPasswordChar && error.Text == "Hesap bilgilerine erişilemedi. Tekrar deneyin."
            && form.Visible && !SessionManager.IsLoggedIn, "locked login form stays open without technical details");
        Console.WriteLine($"Login DPI {form.DeviceDpi}");
    }

    static void CsvFields()
    {
        var method = typeof(ReportsControl).GetMethod("CsvRow", BindingFlags.Static | BindingFlags.NonPublic);
        foreach (string culture in new[] { "tr-TR", "en-US" })
        {
            CultureInfo.CurrentCulture = new(culture);
            string separator = CultureInfo.CurrentCulture.TextInfo.ListSeparator;
            string[] fields = { "Çağla, \"Diş\";\r\nNot", "=1", " +2", "-3", "\t@x" };
            var row = (string)method.Invoke(null, new object[] { fields });
            Check(row == string.Join(separator, "\"Çağla, \"\"Diş\"\";\r\nNot\"", "'=1", "' +2", "'-3", "'\t@x"),
                "production CSV escaping " + culture);
        }
    }
}
