using DentaCare.Helpers;
using DentaCare.Repositories;
using DentaCare.Models;
using Microsoft.Data.Sqlite;
using System.Reflection;
using System.Collections;
static class SetupTests
{
    static void Check(bool ok, string label) { if (!ok) throw new Exception(label); Console.WriteLine("PASS " + label); }
    public static void Run()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        var asm = typeof(AppServices).Assembly;
        var type = asm.GetType("DentaCare.Data.DatabaseSeeder");
        var init = asm.GetType("DentaCare.Data.DatabaseInitializer").GetMethod("Initialize", BindingFlags.Static | BindingFlags.NonPublic);
        var start = asm.GetType("DentaCare.Program").GetMethod("InitializeServices", BindingFlags.NonPublic | BindingFlags.Static);
        string ka = "kaankuyucak", ay = "aysenuratmaca";
        string Pw() => Guid.NewGuid().ToString("N");
        var pw = new Dictionary<string, string> { { ka, Pw() }, { ay, Pw() } };
        foreach (var scenario in new[] { "ui", "partial", "conflict", "rollback", "race", "repair" })
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
            var settings = new SqliteConnectionStringBuilder { DataSource = path, Pooling = false, ForeignKeys = true };
            Func<SqliteConnection> factory = () => new(settings.ConnectionString);
            object Sql(string sql) { using var c = factory(); c.Open(); using var cmd = c.CreateCommand(); cmd.CommandText = sql; return cmd.ExecuteScalar(); }
            long Count(string table) => (long)Sql("SELECT count(*) FROM " + table);
            try
            {
                init.Invoke(null, new object[] { factory });
                object Seeder() => Activator.CreateInstance(type, new object[] { factory });
                int Missing() => ((ICollection)type.GetMethod("GetMissingDentists").Invoke(Seeder(), null)).Count;
                void Complete(Dictionary<string, string> pass) => type.GetMethod("CompleteSetup").Invoke(Seeder(), new object[] { pass });
                bool Start() => (bool)start.Invoke(null, new object[] { factory });
                var users = new UserRepository(factory);
                int Add(string name, UserRole role, bool active = true) => users.Add(new User { Username = name, FullName = "Test Name", Email = "x@example.invalid", Role = role, IsActive = active }, Pw());
                if (scenario == "ui")
                {
                    pw[ka] = Pw()[..8];
                    bool shortRejected = false;
                    try { Complete(new() { { ka, pw[ka] }, { ay, Pw()[..7] } }); }
                    catch (TargetInvocationException ex) { shortRejected = ex.InnerException.Message.Contains("8 characters"); }
                    Check(shortRejected && Count("Users") == 0, "setup short password rolls back");
                    Check(Missing() == 2 && Count("Users") == 0, "empty");
                    int patient = Add("synthetic", UserRole.Patient);
                    var patientHash = users.GetById(patient).PasswordHash;
                    bool Dialog(bool cancel)
                    {
                        using var timer = new System.Windows.Forms.Timer { Interval = 140 };
                        Exception failure = null;
                        timer.Tick += (_, _) =>
                        {
                            timer.Stop();
                            var form = Application.OpenForms.Cast<Form>().Single();
                            try
                            {
                                Check(form.GetType().Name == "InitialSetupForm", "setup dialog");
                                form.Opacity = 0;
                                var boxes = form.Controls.OfType<TextBox>().OrderBy(x => x.Top).ThenBy(x => x.Left).ToArray();
                                var show = form.Controls.OfType<CheckBox>().Single();
                                Check(boxes.Length == 4 && boxes.All(x => x.UseSystemPasswordChar), "masked");
                                show.Checked = true; Check(boxes.All(x => !x.UseSystemPasswordChar), "show passwords"); show.Checked = false;
                                if (cancel) { ((Button)form.CancelButton).PerformClick(); return; }
                                var ok = (Button)form.AcceptButton;
                                boxes[0].Text = boxes[1].Text = Pw()[..7]; ok.PerformClick();
                                Check(form.Visible && Count("Users") == 1, "short rejected");
                                boxes[0].Text = pw[ka]; boxes[1].Text = Pw(); ok.PerformClick();
                                Check(form.Visible && Count("Users") == 1, "mismatch rejected");
                                boxes[1].Text = pw[ka]; boxes[2].Text = boxes[3].Text = pw[ay]; ok.PerformClick();
                                if (form.DialogResult != DialogResult.OK) throw new Exception("save failed");
                            }
                            catch (Exception ex) { failure = ex; form.Close(); }
                        };
                        timer.Start(); bool result = Start(); if (failure != null) throw failure; return result;
                    }
                    Check(!Dialog(true) && Count("Users") == 1 && Missing() == 2 && (long)Sql("pragma user_version") == 0, "cancel");
                    Check(Dialog(false) && Missing() == 0 && Count("Users") == 3 && Count("DentistProfiles") == 2, "created");
                    Check(AppServices.Auth.Login(ka, pw[ka]).Success, "setup eight character sign-in");
                    var k = users.GetByUsername(ka); var a = users.GetByUsername(ay);
                    var docs = new DentistRepository(factory);
                    Check(k.Id != 1 && k.FullName == "Kaan Kuyucak" && a.FullName == "Ayşe Nur Atmaca" && k.Phone == "" && a.Phone == "" && k.Email == ka + "@example.com" && a.Email == ay + "@example.com" && docs.GetById(a.Id).Specialty == "Orthodontics" && docs.GetById(k.Id).Specialty == "General Dentistry", "names Turkish and profiles");
                    Check(k.PasswordHash != pw[ka] && PasswordHelper.VerifyPassword(pw[ka], k.PasswordHash) && PasswordHelper.VerifyPassword(pw[ay], a.PasswordHash) && !PasswordHelper.VerifyPassword(pw[ka], a.PasswordHash), "distinct hashes");
                    Check(AppServices.Auth.Login(ka, pw[ka]).Success && AppServices.Dentists.GetAllDentists().Count == 2 && AppServices.Availability.GetSlotsForDentist(k.Id).Count == 0 && AppServices.Appointments.GetDentistAppointments(k.Id).Count == 0 && AppServices.Treatments.GetDentistTreatments(k.Id).Count == 0 && AppServices.Reports.GetDentistDashboardSummary(k.Id).TotalPatients == 0, "six real services and no sample data");
                    AppServices.Auth.Logout();
                    var t = DateTime.Today.AddDays(1);
                    int slot = new AvailabilityRepository(factory).AddSlot(k.Id, t, t.AddHours(1)).Value;
                    var appts = new AppointmentRepository(factory); int id = appts.Save(patient, slot, "test").Id;
                    appts.ChangeStatus(id, k.Id, AppointmentStatus.Confirmed);
                    // Simulate a started visit inside the temporary database.
                    Sql("UPDATE Availability SET SlotStart='2020-01-01T09:00:00', SlotEnd='2020-01-01T10:00:00' WHERE Id=" + slot);
                    if (!appts.ChangeStatus(id, k.Id, AppointmentStatus.Completed)) throw new Exception("started visit");
                    new TreatmentRepository(factory).Save(k.Id, new Treatment { AppointmentId = id, ProcedureName = "Test" });
                    Complete(new() { { ka, Pw() }, { ay, Pw() } });
                    Check(Missing() == 0 && Start() && users.GetById(patient).PasswordHash == patientHash && users.GetById(k.Id).PasswordHash == k.PasswordHash && Count("Users") == 3 && Count("Availability") == 1 && Count("Appointments") == 1 && Count("Treatments") == 1 && appts.GetById(id, k.Id, UserRole.Dentist).HasTreatment, "restart no dialog and history");
                    Sql("UPDATE Users SET IsActive=0 WHERE Username='kaankuyucak'; DELETE FROM Users WHERE Username='aysenuratmaca'");
                    Complete(pw);
                    Check(Missing() == 0 && !users.GetById(k.Id).IsActive && users.GetByUsername(ay) == null && Count("DentistProfiles") == 1, "deletion and deactivation cannot reopen");
                }
                else if (scenario == "partial")
                {
                    int old = Add(ka.ToUpperInvariant(), UserRole.Dentist, false);
                    Sql("INSERT INTO DentistProfiles SELECT Id,'Original','42' FROM Users");
                    var hash = users.GetById(old).PasswordHash;
                    Check(Missing() == 1, "one missing");
                    Complete(new() { { ay, pw[ay] } });
                    Check(Count("Users") == 2 && !users.GetById(old).IsActive && users.GetById(old).PasswordHash == hash && (string)Sql("SELECT Specialty FROM DentistProfiles WHERE Room='42'") == "Original", "NOCASE passive profile preserved");
                }
                else if (scenario == "conflict")
                {
                    int old = Add(ay.ToUpperInvariant(), UserRole.Patient);
                    bool conflict = false; try { Complete(pw); } catch (TargetInvocationException e) { conflict = e.InnerException.Message.Contains("different role"); }
                    Check(conflict && Count("Users") == 1 && users.GetById(old).Role == UserRole.Patient && Count("DentistProfiles") == 0, "different role");
                }
                else if (scenario == "rollback")
                {
                    Sql("CREATE TRIGGER fail_second BEFORE INSERT ON DentistProfiles WHEN NEW.Specialty='Orthodontics' BEGIN SELECT RAISE(ABORT,'test'); END");
                    bool failed = false; try { Complete(pw); } catch (TargetInvocationException e) { failed = e.InnerException is SqliteException; }
                    Check(failed && Count("Users") == 0 && Count("DentistProfiles") == 0 && Missing() == 2 && (long)Sql("pragma user_version") == 0, "rollback");
                }
                else if (scenario == "race")
                {
                    var alt = new Dictionary<string, string> { { ka, Pw() }, { ay, Pw() } };
                    using var gate = new Barrier(2);
                    Task Race(Dictionary<string, string> pass) => Task.Run(() => { gate.SignalAndWait(); Complete(pass); });
                    Task.WaitAll(Race(pw), Race(alt));
                    var winner = PasswordHelper.VerifyPassword(pw[ka], users.GetByUsername(ka).PasswordHash) ? pw : alt;
                    Check(Count("Users") == 2 && Count("DentistProfiles") == 2 && winner.All(x => PasswordHelper.VerifyPassword(x.Value, users.GetByUsername(x.Key).PasswordHash)), "concurrent consistent passwords");
                }
                else
                {
                    Add(ka, UserRole.Dentist); Check(Missing() == 1 && Count("DentistProfiles") == 0, "no partial profile on preview");
                    Add(ay, UserRole.Dentist); Check(Missing() == 0 && Count("DentistProfiles") == 2 && Count("Users") == 2, "missing profiles repaired");
                }
                if (Sql("pragma foreign_key_check") != null) throw new Exception("foreign keys");
            }
            finally { File.Delete(path); }
        }
    }
}
