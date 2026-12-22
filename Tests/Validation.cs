using DentaCare.Controls.Patient;
using DentaCare.Controls.Shared;
using DentaCare.Controls.Dentist;
using DentaCare.Helpers;
using DentaCare.Models;
using DentaCare.Repositories;
using Microsoft.Data.Sqlite;
using System.Reflection;
using static DentaCare.Helpers.AppServices;
static class ValidationTests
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
            using var host = new Form { ClientSize = new Size(836, 610), Opacity = 0, ShowInTaskbar = false };
            host.Show();
            void Display(Control c) { host.Controls.Clear(); c.Dock = DockStyle.Fill; host.Controls.Add(c); Application.DoEvents(); }
            int p = Auth.RegisterPatient("test.user", pw, "Sample User", "a@example.invalid", "").Data.Id;
            int q = Auth.RegisterPatient("test.other", pw, "Private Name", "b@example.invalid", "").Data.Id;
            void Login(string n) { Auth.Logout(); if (!Auth.Login(n, pw).Success) throw new Exception("login"); }
            Login("aysenuratmaca"); int d = SessionManager.CurrentUser.Id;
            Login("test.user");
            var users = new UserRepository(factory);
            const string bad = "05550000001asd", name = "Çağla Öztürk", mail = "sample@example.com";
            bool Save(string phone) => Auth.UpdateProfile(p, name, mail, phone).Success;
            const string good = "05550000001";
            Check(Save(good) && users.GetById(p).Phone == good && users.GetById(p).FullName == name, "leading zero and Turkish");
            foreach (string s in new[] { bad, "0555!0000001", "0555000000", "055500000011", "123456", "1234567890123456", "++905550000001", "+9005550000001", "05(55-0000001", "0555--0000001" })
                Check(!Save(s) && users.GetById(p).Phone == good, "bad phone not stored " + s);
            foreach (string s in new[] { "", "0555 123 4567", "(0212) 123-4567", "+90 (555) 123 4567", "0090 555 123 4567", "+1 202-555-0123", "5551234567", "1234567" })
                Check(Save(s) && users.GetById(p).Phone == s, "valid phone " + s);
            Check(!Auth.RegisterPatient("test.bad", pw, name, mail, bad).Success && users.GetByUsername("test.bad") == null, "invalid register");
            Check(!Auth.RegisterPatient("TEST.USER", pw, name, mail, "").Success, "duplicate");
            Check(!Auth.RegisterPatient(" ", pw, name, mail, "").Success, "empty username");
            Check(!Auth.RegisterPatient("test.none", "    ", name, mail, "").Success, "blank password");
            foreach (var s in new[] { "", "   ", "123", "Ali1", "A", "Ali<script>" }) Check(!Auth.UpdateProfile(p, s, mail, good).Success, "bad name");
            Check(Auth.UpdateProfile(p, "Şule D’Angelo-Öz", mail, good).Success, "punctuation");
            foreach (var s in new[] { "", "  ", "noemail", "a@b", "a..x@b.com", "a@b..com", "a@-b.com", "a.@b.com", "a@b.c d", "a@b.c@d.com" }) Check(!Auth.UpdateProfile(p, name, s, good).Success, "bad email " + s);
            Check(ValidationHelper.IsValidEmail("a+b@test.example.com"), "valid email");
            Check(!Auth.ChangePassword(p, " ", pw).Success && !Auth.ChangePassword(p, "wrong", pw).Success, "current");
            Check(!Auth.ChangePassword(p, pw, new string(' ', 8)).Success &&
                !ValidationHelper.IsValidPassword(new string('a', 4)), "policy");
            using (var profile = new MyProfileControl(() => { }))
            {
                Display(profile); profile.RefreshData();
                var t = Field<TextBox>(profile, "_txtPhone"); t.Focus(); t.SelectAll(); t.Paste(good);
                Check(t.Focused && t.Text == good, "focus valid paste");
                bool Blocked(char c)
                {
                    var args = new KeyPressEventArgs(c);
                    typeof(Control).GetMethod("OnKeyPress", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(t, new object[] { args }); return args.Handled;
                }
                Check(Blocked('a') && Blocked('!') && !Blocked('0') && !Blocked('\b') && !Blocked('\t'), "keypress");
                t.AppendText("a"); Check(t.Text == good, "letter");
                t.SelectAll(); t.Paste(bad); Check(t.Text == good, "paste invalid");
                t.SelectAll(); t.Paste("x"); Check(t.Text == good, "short paste invalid");
                t.SelectAll(); t.SelectedText = ""; Check(t.Text == "", "delete");
            }
            using (var reg = new DentaCare.Forms.Auth.RegisterForm())
            {
                reg.ShowInTaskbar = false; reg.Opacity = 0; reg.Show(); Application.DoEvents();
                var t = Field<TextBox>(reg, "_txtPhone"); t.Focus(); t.Paste(bad); Check(t.Text == "", "register paste");
                foreach (var pair in new Dictionary<string, string> { { "_txtFullName", name }, { "_txtUsername", "test.mismatch" }, { "_txtEmail", mail }, { "_txtPassword", pw }, { "_txtConfirm", pw + "!" } })
                    Field<TextBox>(reg, pair.Key).Text = pair.Value;
                reg.GetType().GetMethod("BtnCreate_Click", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(reg, new object[] { reg, EventArgs.Empty });
                Check(Field<Label>(reg, "_lblError").Text.Contains("match") && users.GetByUsername("test.mismatch") == null, "confirm");
            }
            Check(!Auth.Login("' OR 1=1 --", pw).Success, "SQL login");
            Login("aysenuratmaca");
            var day = DateTime.Today.AddDays(2);
            bool Add(int h, int e) => AppServices.Availability.AddSlot(d, day.AddHours(h), day.AddHours(e)).Success;
            Check(!Add(10, 10) && !Add(10, 9) && !Add(-100, -99), "invalid times");
            Check(Add(9, 11) && !Add(9, 11) && !Add(10, 12) && Add(11, 12), "overlap adjacent");
            var slots = AppServices.Availability.GetSlotsForDentist(d, day); Check(slots.Count == 2, "stored slots");
            int first = slots[0].Id, second = slots[1].Id;
            using (var db = factory())
            {
                db.Open(); using var cmd = db.CreateCommand(); cmd.CommandText = "INSERT INTO Availability(DentistId,SlotStart,SlotEnd) VALUES ($d,'2000-01-01T10:00:00','2000-01-01T11:00:00') RETURNING Id"; cmd.Parameters.AddWithValue("$d", d);
                int past = Convert.ToInt32(cmd.ExecuteScalar());
                Login("test.user"); Check(!Appointments.BookAppointment(p, past, "past").Success, "past slot");
            }
            Check(!Appointments.BookAppointment(p, 0, "test").Success && !Appointments.BookAppointment(p, first, "   ").Success, "slot and reason");
            const string sql = "O'Brien'); DROP TABLE Users; --";
            var a = Appointments.BookAppointment(p, first, sql).Data;
            Check(a.Reason == sql && users.GetById(p) != null, "literal sql");
            Login("test.other");
            Check(!Appointments.BookAppointment(q, first, "test").Success && !Appointments.CancelAppointment(a.Id, q).Success, "double booking and ownership");
            Login("test.user");
            Check(Appointments.RescheduleAppointment(a.Id, p, second, "new").Success, "reschedule");
            Check(Appointments.CancelAppointment(a.Id, p).Success && !Appointments.CancelAppointment(a.Id, p).Success, "cancel once");
            int id = Appointments.BookAppointment(p, second, "test").Data.Id;
            Login("aysenuratmaca");
            Check(!AppServices.Availability.DeleteSlot(second, d).Success, "booked deletion");
            Check(!Appointments.CompleteAppointment(id, d).Success && !Appointments.ApproveAppointment(a.Id, d).Success, "invalid transitions");
            Check(!Treatments.SaveTreatment(d, id, "Procedure", "", "").Success, "not completed");
            Check(Appointments.ApproveAppointment(id, d).Success && !Appointments.CompleteAppointment(id, d).Success, "future completion denied");
            // Advance only the isolated fixture to the start of the visit for the treatment tests.
            using (var db = factory())
            {
                db.Open(); using var move = db.CreateCommand();
                move.CommandText = "UPDATE Availability SET SlotStart=$start, SlotEnd=$end WHERE Id=$slot";
                move.Parameters.AddWithValue("$start", DateTime.Now.AddMinutes(-10));
                move.Parameters.AddWithValue("$end", DateTime.Now.AddMinutes(50));
                move.Parameters.AddWithValue("$slot", second);
                if (move.ExecuteNonQuery() != 1 || !Appointments.CompleteAppointment(id, d).Success) throw new Exception("started visit");
            }
            Check(!Treatments.SaveTreatment(d, id, "  ", "", "").Success && Treatments.GetTreatmentByAppointment(id) == null, "missing procedure");
            Check(Treatments.SaveTreatment(d, id, "Procedure", "Upper left", sql).Success && Treatments.GetTreatmentByAppointment(id).Notes == sql, "area notes");
            Check(Treatments.SaveTreatment(d, id, "Procedure", "", "").Success, "optional fields");
            Login("test.user"); Check(Save(good) && users.GetById(p).Phone == good, "recovery");
            CheckLegacyPasswords(users, "test.user");
            CheckLegacyPasswords(users, "aysenuratmaca");
        }
        finally { File.Delete(path); }
    }

    static void CheckLegacyPasswords(UserRepository users, string username)
    {
        var account = users.GetByUsername(username);
        for (int length = 4; length <= 7; length++)
        {
            // Simulate a pre-policy hash in the temporary database only.
            string old = Guid.NewGuid().ToString("N")[..length];
            int id = account.Id;
            if (!users.UpdatePassword(id, users.GetById(id).PasswordHash, old))
                throw new Exception("legacy fixture");
            string hash = users.GetById(id).PasswordHash;
            string label = $"{account.Role} legacy length {length}";
            Check(Auth.Login(username, old).Success && users.GetById(id).PasswordHash == hash, label + " login");
            foreach (int size in new[] { 4, 7 })
                Check(!Auth.ChangePassword(id, old, new string('a', size)).Success &&
                    users.GetById(id).PasswordHash == hash, label + " reject length " + size);
            string next = new string('a', 8);
            Check(Auth.Login(username, old).Success && Auth.ChangePassword(id, old, next).Success &&
                !Auth.Login(username, old).Success && Auth.Login(username, next).Success, label + " upgrade");
            Auth.Logout();
        }
    }
}
