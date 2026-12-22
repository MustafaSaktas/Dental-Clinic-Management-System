using DentaCare.Controls.Patient;
using DentaCare.Controls.Shared;
using DentaCare.Controls.Dentist;
using DentaCare.Helpers;
using DentaCare.Models;
using DentaCare.Repositories;
using Microsoft.Data.Sqlite;
using System.Reflection;
using static DentaCare.Helpers.AppServices;
static class AppointmentsTests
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
            void Login(string n) { Auth.Logout(); if (!Auth.Login(n, pw).Success) throw new Exception("login"); }
            Login("aysenuratmaca"); int d = SessionManager.CurrentUser.Id;
            var ar = new AppointmentRepository(factory); var tr = new TreatmentRepository(factory); var sr = new AvailabilityRepository(factory);
            var av = AppServices.Availability; var a = Appointments;
            int Sql(string text, params object[] args) { using var db = factory(); db.Open(); using var cmd = db.CreateCommand(); cmd.CommandText = text; for (int i = 0; i < args.Length; i++) cmd.Parameters.AddWithValue("$v" + i, args[i]); return Convert.ToInt32(cmd.ExecuteScalar()); }
            int Slot(DateTime t) => Sql("INSERT INTO Availability(DentistId,SlotStart,SlotEnd) VALUES($v0,$v1,$v2) RETURNING Id", d, t, t.AddMinutes(1));
            int Fixture(int slot, string status) => Sql("INSERT INTO Appointments(PatientId,SlotId,Reason,Status,CreatedAt) VALUES($v0,$v1,'test',$v2,$v3) RETURNING Id", p, slot, status, DateTime.Now.AddDays(-4));
            bool Open(int slot, DateTime day) => av.GetAvailableSlots(d, day).Any(x => x.Id == slot);
            Appointment Read(int id) => ar.GetById(id, d, UserRole.Dentist);
            bool Complete(int id) => a.CompleteAppointment(id, d).Success;
            bool Treat(int id) => Treatments.SaveTreatment(d, id, "Test", "All", "").Success;
            bool RawTreat(int id) => tr.Save(d, new Treatment { AppointmentId = id, ProcedureName = "Invalid" });
            var now = DateTime.Now; var day = now.Date.AddDays(1);
            int yesterday = Slot(now.AddDays(-1)), past = Slot(now.AddMinutes(-10)), today = Slot(now.AddMinutes(10));
            int old = Fixture(Slot(now.AddDays(-2)), "Confirmed");
            int legacy = Fixture(Slot(day.AddHours(18)), "Completed");
            int tid = Sql("INSERT INTO Treatments(AppointmentId,ProcedureName,CreatedAt) VALUES($v0,'Legacy',$v1) RETURNING Id", legacy, now);
            int legacyEmpty = Fixture(Slot(day.AddHours(19)), "Completed");
            Check(!Treat(legacyEmpty) && !RawTreat(legacyEmpty), "legacy new treatment blocked");
            Check(!Treat(legacy) && !RawTreat(legacy), "legacy overwrite blocked");
            Check(Complete(old) && Treat(old), "past confirmed and treatment");
            Check(!Complete(old) && !a.RejectAppointment(old, d).Success, "completed terminal");
            Check(!av.AddSlot(d, now, now.AddMinutes(1)).Success && !av.AddSlot(d, now.AddDays(-1), now).Success, "now and past slots");
            Check(sr.AddSlot(d, now.AddMinutes(-3), now) == null, "direct past slot");
            int Add(int h) => av.AddSlot(d, day.AddHours(h), day.AddHours(h + 1)).Data.Id;
            int s1 = Add(9), s2 = Add(10), s3 = Add(11), s4 = Add(12);
            Check(!av.AddSlot(d, day.AddHours(9), day.AddHours(10)).Success, "duplicate");
            Check(!av.AddSlot(d, day.AddHours(9.5), day.AddHours(10.5)).Success, "overlap");
            Check(Open(today, now) && !Open(past, now), "today filter");
            Login("test.user");
            int Book(int s) => a.BookAppointment(p, s, "Test").Data.Id;
            Check(!a.BookAppointment(p, yesterday, "x").Success, "past date");
            Check(!a.BookAppointment(p, past, "x").Success, "past today");
            Check(!a.BookAppointment(p, Slot(DateTime.Now), "x").Success, "now booking");
            int same = Book(today), future = Book(s1), reject = Book(s2), cancel = Book(s3);
            Check(!Open(today, now) && same > 0, "future today booking");
            Check(!a.RescheduleAppointment(future, p, past, "Test").Success, "past reschedule");
            Check(!a.RescheduleAppointment(future, p, s2, "Test").Success, "busy reschedule");
            Check(Read(future).SlotId == s1 && !Open(s1, day), "old held");
            Check(a.CancelAppointment(cancel, p).Success && Open(s3, day), "cancel releases");
            Check(!a.RescheduleAppointment(cancel, p, s3, "Test").Success, "cancel terminal");
            Login("test.other");
            Check(!a.BookAppointment(q, s1, "Test").Success, "double booking");
            Check(!a.CancelAppointment(future, q).Success, "cancel ownership");
            Login("aysenuratmaca");
            Check(!av.DeleteSlot(s1, d).Success && !av.DeleteSlot(s3, d).Success, "held and history deletion");
            Check(!Complete(future) && !Treat(future), "pending denied");
            Check(a.ApproveAppointment(future, d).Success && a.ApproveAppointment(same, d).Success, "future approval");
            var result = a.CompleteAppointment(future, d);
            Check(!result.Success && result.Message.Contains("scheduled start time"), "tomorrow completion warning");
            Check(!Complete(same) && Read(same).Status == AppointmentStatus.Confirmed, "today early");
            Check(!ar.ChangeStatus(future, d, AppointmentStatus.Completed), "repository early");
            Check(!Treat(future) && !RawTreat(future), "confirmed treatment denied");
            Check(!a.RejectAppointment(future, d).Success, "confirmed reject denied");
            Check(a.RejectAppointment(reject, d).Success && Open(s2, day), "reject releases");
            foreach (int id in new[] { cancel, reject, old })
            {
                Check(!a.ApproveAppointment(id, d).Success && !Complete(id), "terminal " + id);
            }
            Check(!Treat(reject) && !Treat(cancel), "rejected cancelled treatment denied");
            Login("test.user");
            Check(!a.RescheduleAppointment(reject, p, s2, "x").Success && !a.RescheduleAppointment(old, p, s2, "x").Success, "terminal reschedule denied");
            Check(a.RescheduleAppointment(future, p, s4, "Test").Success && Read(future).Status == AppointmentStatus.Pending, "reschedule pending");
            Check(Open(s1, day) && !Open(s4, day), "new held old released");
            Check(a.GetPatientAppointments(p).Any(x => x.Id == old) && Treatments.GetPatientTreatments(p).Any(x => x.AppointmentId == old), "past readable");
            Login("aysenuratmaca");
            var boundary = DateTime.Now.AddSeconds(1);
            int edge = Fixture(Slot(boundary), "Confirmed");
            Check(!Complete(edge), "before boundary");
            while (DateTime.Now < boundary) Thread.Sleep(2);
            Check(Complete(edge) && Treat(edge), "at or just after boundary");
            Check(Read(legacy).Status == AppointmentStatus.Completed && Sql("SELECT COUNT(*) FROM Treatments WHERE Id=$v0 AND ProcedureName='Legacy'", tid) == 1, "legacy preserved");
            Check(Sql("SELECT count(*) FROM pragma_foreign_key_check") == 0, "foreign keys");
        }
        finally { File.Delete(path); }
    }
}
