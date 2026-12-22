using DentaCare.Controls.Patient;
using DentaCare.Controls.Shared;
using DentaCare.Controls.Dentist;
using DentaCare.Helpers;
using DentaCare.Models;
using DentaCare.Repositories;
using Microsoft.Data.Sqlite;
using System.Reflection;
using static DentaCare.Helpers.AppServices;
static class IntegrationTests
{
    static T Field<T>(object c, string n) => (T)c.GetType().GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(c);
    static void Check(bool ok, string name) { if (!ok) throw new Exception(name); Console.WriteLine("PASS " + name); }
    public static void Run()
    {
        ApplicationConfiguration.Initialize(); Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        var path = Path.Combine(Path.GetTempPath(), "Denta10D-" + Guid.Parse(Environment.GetEnvironmentVariable("TEST_DB_ID")) + ".db");
        Func<SqliteConnection> factory = () => new(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false, ForeignKeys = true }.ConnectionString);
        try
        {
            var asm = typeof(AppServices).Assembly;
            if (Environment.GetEnvironmentVariable("REOPEN") == "yes")
            {
                Check(File.Exists(path), "extra db present");
                Check((bool)asm.GetType("DentaCare.Program").GetMethod("InitializeServices", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { factory }), "extra reopen without setup");
                Check(Auth.Login("test.user", Environment.GetEnvironmentVariable("TEST_NEXT")).Success, "extra reopen changed password");
                var person = SessionManager.CurrentUser;
                Check(person.FullName == "Çağla Öztürk" && person.Phone == "05550000001" && person.Email == "t@example.org", "extra profile retained");
                Check(Appointments.GetPatientAppointments(person.Id).Single(x => x.Status == AppointmentStatus.Completed).HasTreatment && Treatments.GetPatientTreatments(person.Id).Single().ProcedureName == "Diş Çekimi", "extra completed with treatment");
                Auth.Logout();
                int dentist = Auth.Login("kaankuyucak", Environment.GetEnvironmentVariable("TEST_PW")).Data.Id;
                Check(Reports.GetStatusBreakdown(dentist).Sum(x => x.Value) == 4 && Reports.GetTreatmentBreakdown(dentist).Single().Value == 1 && Dentists.GetAllDentists().Count == 2, "extra report restart");
                return;
            }
            asm.GetType("DentaCare.Data.DatabaseInitializer").GetMethod("Initialize", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { factory });
            string pw = Environment.GetEnvironmentVariable("TEST_PW");
            var seed = asm.GetType("DentaCare.Data.DatabaseSeeder");
            seed.GetMethod("CompleteSetup").Invoke(Activator.CreateInstance(seed, new object[] { factory }), new object[] { new Dictionary<string, string> { { "kaankuyucak", pw }, { "aysenuratmaca", pw } } });
            asm.GetType("DentaCare.Program").GetMethod("InitializeServices", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { factory });
            int p = Auth.RegisterPatient("test.user", pw, "Sample User", "a@example.invalid", "").Data.Id;
            int q = Auth.RegisterPatient("test.other", pw, "Private Name", "b@example.invalid", "").Data.Id;
            var users = new UserRepository(factory);
            var ar = new AppointmentRepository(factory);
            var a = Appointments; var av = AppServices.Availability;
            const string patient = "test.user", doc = "kaankuyucak", other = "aysenuratmaca", name = "Çağla Öztürk", phone = "05550000001";
            var next = Environment.GetEnvironmentVariable("TEST_NEXT");
            void Login(string username)
            {
                Auth.Logout();
                if (!Auth.Login(username, username == patient ? next : pw).Success) throw new Exception("login");
            }
            int Count(string sql)
            {
                using var db = factory(); db.Open(); using var cmd = db.CreateCommand(); cmd.CommandText = sql;
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
            Check(p != q && users.GetById(p).Role == UserRole.Patient, "auth registration");
            Check(!Auth.RegisterPatient("TEST.USER", pw, name, "t@example.org", phone).Success && !Auth.IsUsernameAvailable(patient), "auth uniqueness");
            Check(!Auth.Login(patient, next).Success && SessionManager.CurrentUser == null, "auth wrong");
            Check(Auth.Login(patient, pw).Success && SessionManager.CurrentUser.Role == UserRole.Patient, "auth patient");
            Check(Auth.UpdateProfile(p, name, "t@example.org", phone).Success && users.GetById(p).Phone == phone, "auth profile");
            Check(!Auth.UpdateProfile(q, name, "t@example.org", phone).Success, "auth ownership");
            var hash = users.GetById(p).PasswordHash;
            Check(PasswordHelper.VerifyPassword(pw, hash) && hash != pw && SessionManager.CurrentUser.PasswordHash == "", "auth hash");
            Check(Auth.ChangePassword(p, pw, next).Success && PasswordHelper.VerifyPassword(next, users.GetById(p).PasswordHash), "auth change");
            Auth.Logout();
            Check(!Auth.Login(patient, pw).Success, "auth old");
            Check(Auth.Login(patient, next).Success, "auth new");
            var docs = Dentists.GetAllDentists();
            int d = users.GetByUsername(doc).Id, e = users.GetByUsername(other).Id;
            var day = DateTime.Today.AddDays(2);
            Check(docs.Count == 2 && docs.Single(x => x.UserId == d).FullName == "Kaan Kuyucak" && docs.Single(x => x.UserId == e).Specialty == "Orthodontics", "schedule joins");
            Check(!av.AddSlot(d, day, day.AddHours(1)).Success, "schedule role");
            Login(doc);
            Check(SessionManager.CurrentUser.Role == UserRole.Dentist && SessionManager.CurrentUser.Id == d, "auth dentist");
            int Slot(int dentist, int h) => av.AddSlot(dentist, day.AddHours(h), day.AddHours(h + 1)).Data.Id;
            int s1 = Slot(d, 9), s2 = Slot(d, 10), s3 = Slot(d, 11), s4 = Slot(d, 12), s5 = Slot(d, 13);
            Check(av.GetSlotsForDentist(d, day).Count == 5, "schedule creation");
            Check(!av.AddSlot(d, day.AddHours(9.5), day.AddHours(11)).Success, "schedule overlap");
            Check(!av.AddSlot(d, day.AddDays(-4), day.AddDays(-3)).Success, "schedule past");
            Login(other);
            int independent = Slot(e, 9);
            Check(!av.DeleteSlot(s1, d).Success && !av.DeleteSlot(s1, e).Success && !av.AddSlot(d, day.AddHours(17), day.AddHours(18)).Success, "extra schedule ownership");
            Check(independent != s1 && av.GetSlotsForDentist(e, day).Single().Id == independent, "schedule independent");
            Login(patient);
            int Book(int s) => a.BookAppointment(p, s, "Ağrı, kontrol; takip").Data.Id;
            bool Free(int s) => av.GetAvailableSlots(d, day).Any(x => x.Id == s);
            Appointment Read(int id) => ar.GetById(id, p, UserRole.Patient);
            int visit = Book(s1), cancel = Book(s2), reject = Book(s3), move = Book(s4);
            Check(Read(visit).Status == AppointmentStatus.Pending && !Free(s1), "appointment pending");
            Check(!a.BookAppointment(p, independent, "test").Success, "appointment patient overlap");
            Check(!a.RescheduleAppointment(move, p, s1, "busy").Success && Read(move).SlotId == s4 && !Free(s4), "appointment failed move");
            Check(a.RescheduleAppointment(move, p, s5, "new").Success && Free(s4) && !Free(s5) && Read(move).SlotId == s5, "appointment move");
            Check(a.CancelAppointment(cancel, p).Success && Free(s2), "appointment cancel");
            Login("test.other");
            Check(!a.BookAppointment(q, s1, "test").Success, "appointment duplicate");
            Check(!a.CancelAppointment(move, q).Success && !a.RescheduleAppointment(move, q, s4, "test").Success && a.GetPatientAppointments(p).Count == 0, "appointment ownership");
            int separate = a.BookAppointment(q, independent, "other clinic").Data.Id;
            Login(other);
            Check(!a.ApproveAppointment(visit, e).Success && !a.ApproveAppointment(visit, d).Success, "appointment dentist");
            Check(a.ApproveAppointment(separate, e).Success, "appointment independent");
            Login(doc);
            Check(a.RejectAppointment(reject, d).Success && Free(s3), "appointment reject");
            Check(!av.DeleteSlot(s3, d).Success && !av.DeleteSlot(s2, d).Success && !av.DeleteSlot(s1, d).Success, "schedule history");
            Check(!a.CompleteAppointment(visit, d).Success && !a.ApproveAppointment(reject, d).Success && !a.ApproveAppointment(cancel, d).Success, "appointment invalid");
            Check(a.ApproveAppointment(visit, d).Success && Read(visit).Status == AppointmentStatus.Confirmed, "appointment approve");
            Check(!a.CompleteAppointment(visit, d).Success && Read(visit).Status == AppointmentStatus.Confirmed, "appointment early");
            bool Save(int id, int dentist, string label) => Treatments.SaveTreatment(dentist, id, label, "Upper left", "Kontrol").Success;
            Check(new[] { visit, cancel, reject, move }.All(id => !Save(id, d, "test")), "treatment incomplete");
            // Move the isolated slot across the time boundary, never the Windows clock.
            using (var db = factory())
            {
                db.Open(); using var cmd = db.CreateCommand();
                cmd.CommandText = "UPDATE Availability SET SlotStart=$start, SlotEnd=$end WHERE Id=$slot";
                cmd.Parameters.AddWithValue("$start", DateTime.Now.AddMinutes(-5));
                cmd.Parameters.AddWithValue("$end", DateTime.Now.AddMinutes(55));
                cmd.Parameters.AddWithValue("$slot", s1);
                if (cmd.ExecuteNonQuery() != 1) throw new Exception("fixture");
            }
            Check(a.CompleteAppointment(visit, d).Success && Read(visit).Status == AppointmentStatus.Completed, "appointment complete");
            Check(!a.CompleteAppointment(visit, d).Success && !a.RejectAppointment(visit, d).Success, "appointment terminal");
            Check(!Treatments.SaveTreatment(d, -1, "Test", "", "").Success, "invalid appointment id");
            Login(other);
            Check(!Save(visit, e, "foreign") && !Save(visit, d, "foreign"), "foreign create denied");
            Login(doc);
            const string literal = "O'Neil \"İşlem\"; --";
            var notes = new string('ğ', 8192) + " 🦷";
            var written = Treatments.SaveTreatment(d, visit, literal, "Üst sağ 12", notes);
            var stored = Treatments.GetTreatmentByAppointment(visit);
            Check(written.Success && stored.ProcedureName == literal && stored.ToothNumber == "Üst sağ 12" &&
                stored.Notes == notes && Reports.GetTreatmentBreakdown(d).Single().Label == literal, "literal clinical text");
            Check(Treatments.DeleteTreatment(stored.Id, d).Success, "remove isolated text fixture");
            Check(a.GetPatientsForDentist(d, literal).Count == 0 &&
                a.GetPatientsForDentist(d, "Çağla").Any(), "literal patient search");
            Check(Save(visit, d, "Test"), "treatment create");
            var t = Treatments.GetTreatmentByAppointment(visit);
            Check(t.PatientName == name && t.AppointmentId == visit && Read(visit).HasTreatment, "treatment read");
            Check(Save(visit, d, "Dolgu") && Treatments.GetTreatmentByAppointment(visit).Id == t.Id, "treatment update");
            Login(patient);
            Check(Treatments.GetPatientTreatments(p).Single().ProcedureName == "Dolgu", "extra update reflected");
            Login(other);
            Check(a.GetDentistAppointments(d).Count == 0 && a.GetDentistAppointments(e).All(x => x.Id != visit), "extra isolated visits");
            Check(!Save(visit, e, "foreign") && !Treatments.DeleteTreatment(t.Id, e).Success && Treatments.GetTreatmentByAppointment(visit) == null, "treatment ownership");
            Check(Reports.GetStatusBreakdown(d).Count == 0 && Reports.GetStatusBreakdown(e).Single(x => x.Label == "Confirmed").Value == 1 && Reports.GetTreatmentBreakdown(e).Count == 0, "reports independent");
            Login(doc);
            Check(Treatments.DeleteTreatment(t.Id, d).Success && !Read(visit).HasTreatment && Read(visit).Status == AppointmentStatus.Completed, "treatment delete");
            Check(Treatments.GetPatientTreatments(p).Count == 0, "extra removed"); Check(Save(visit, d, "Diş Çekimi"), "treatment restore");
            Login("test.other");
            Check(Treatments.GetPatientTreatments(p).Count == 0 && Treatments.GetPatientTreatments(q).Count == 0, "treatment patient isolation");
            Login(patient);
            using (var history = new TreatmentHistoryControl())
            {
                history.RefreshData(); var grid = Field<DataGridView>(history, "_grid");
                Check(grid.Rows.Count == 1 && grid.Rows[0].Cells[1].Value.ToString() == "Diş Çekimi", "treatment history grid");
            }
            Check(Reports.GetPatientDashboardSummary(p).TotalTreatments == 1, "reports patient");
            Login(doc);
            var stats = Reports.GetStatusBreakdown(d);
            Check(stats.Sum(x => x.Value) == 4 && stats.Count == 5 && stats.All(x => x.Value == (x.Label == "Confirmed" ? 0 : 1)), "reports status");
            Check(Reports.GetTreatmentBreakdown(d).Single() is { Label: "Diş Çekimi", Value: 1 }, "reports procedure");
            using (var report = new ReportsControl())
            {
                report.RefreshData();
                Check(Field<Label>(report, "_lblTotalAppts").Text == "4" && Field<Label>(report, "_lblTotalTreatments").Text == "1" && Field<Label>(report, "_lblCompletionRate").Text == "25%", "reports cards");
            }
            foreach (var culture in new[] { "tr-TR", "en-US" })
            {
                System.Globalization.CultureInfo.CurrentCulture = new(culture);
                string csv = path + ".csv";
                try
                {
                    Export.Write(d, csv);
                    var contents = File.ReadAllText(csv);
                    Check(new[] { pw, next, hash, users.GetById(p).PasswordHash }.All(s => !contents.Contains(s)),
                        "credentials excluded " + culture);
                    Check(File.ReadAllBytes(csv).Take(3).SequenceEqual(new byte[] { 239, 187, 191 }), "reports BOM " + culture);
                    using var parser = new Microsoft.VisualBasic.FileIO.TextFieldParser(csv);
                    parser.SetDelimiters(culture == "tr-TR" ? ";" : ",");
                    var rows = new List<string[]>();
                    while (!parser.EndOfData) rows.Add(parser.ReadFields());
                    bool Has(string key, string value) => rows.Any(x => x.SequenceEqual(new[] { key, value }));
                    Check(Has("Total Appointments", "4") && Has("Total Treatments", "1") && Has("Completion Rate", "25%") && Has("Diş Çekimi", "1") && stats.All(x => Has(x.Label, x.Value.ToString())), "reports CSV " + culture);
                    var detail = rows.Where(x => x.Length == 6 && x[0] != "ID").ToList();
                    Check(detail.Count == 4 && detail.All(x => x[2] == name && x[3] == "'" + phone && x[5] == Read(int.Parse(x[0])).Status.ToString()) && detail.Any(x => x[4] == "Ağrı, kontrol; takip"), "reports details " + culture);
                }
                finally { File.Delete(csv); }
            }
            Auth.Logout();
            Check(SessionManager.CurrentUser == null && a.GetDentistAppointments(d).Count == 0, "auth logout");
            Check(Count("PRAGMA foreign_keys") == 1, "database enforcement");
            bool rejected = false;
            try { Count("INSERT INTO Treatments(AppointmentId,ProcedureName,CreatedAt) VALUES(-1,'invalid','2000-01-01')"); }
            catch (SqliteException ex) { rejected = ex.SqliteExtendedErrorCode == 787; }
            Check(rejected, "database orphan rejected");
            var savedHash = users.GetById(p).PasswordHash;
            seed.GetMethod("CompleteSetup").Invoke(Activator.CreateInstance(seed, new object[] { factory }), new object[] { new Dictionary<string, string>() });
            Check((bool)asm.GetType("DentaCare.Program").GetMethod("InitializeServices", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { factory }), "database restart");
            Check(Count("SELECT COUNT(*) FROM Users") == 4 && Count("SELECT COUNT(*) FROM DentistProfiles") == 2 && users.GetById(p).PasswordHash == savedHash, "database no duplicates");
            Login(patient);
            Check(Appointments.GetPatientAppointments(p).Count == 4 && Treatments.GetPatientTreatments(p).Single().ProcedureName == "Diş Çekimi", "database clinical history");
            Check(Count("SELECT COUNT(*) FROM pragma_foreign_key_check") == 0 && Count("SELECT COUNT(*) FROM Availability") == 6 && Count("SELECT COUNT(*) FROM Appointments") == 5, "database integrity");
        }
        finally { if (Environment.GetEnvironmentVariable("REOPEN") == "yes") File.Delete(path); }
    }
}
