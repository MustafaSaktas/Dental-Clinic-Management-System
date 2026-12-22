using System.Reflection;
using DentaCare.Forms.Auth;
using DentaCare.Forms.Dentist;
using DentaCare.Forms.Patient;
using DentaCare.Helpers;
using DentaCare.Models;
using Microsoft.Data.Sqlite;
using static DentaCare.Helpers.AppServices;

static class LocalizationTests
{
    static void Check(bool ok, string test)
    {
        if (!ok) throw new Exception(test);
        Console.WriteLine("PASS " + test);
    }

    static IEnumerable<Control> Children(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (var nested in Children(child)) yield return nested;
        }
    }

    static Control Picker(Form form) => form.Controls.Find("languageSelector", true).Single();

    static Button Option(Form form, string code) =>
        Picker(form).Controls.OfType<Button>().Single(b => b.Text == code);

    static void VerifySelector(Form form)
    {
        var panel = Picker(form);
        var original = form.Size;
        string current = panel.Controls.OfType<Button>().Single(b => b.Font.Bold).Text;
        bool dark = panel.BackColor == ThemeManager.Sidebar;
        foreach (string code in new[] { "TR", "ENG" })
        {
            var active = Option(form, code);
            var other = Option(form, code == "TR" ? "ENG" : "TR");
            active.PerformClick();
            Application.DoEvents();
            using var image = new Bitmap(panel.Width, panel.Height);
            panel.DrawToBitmap(image, panel.ClientRectangle);
            bool Underlined(Button b) => image.GetPixel(b.Left + b.Width / 2, b.Bottom - 1).ToArgb()
                == (dark ? ColorTranslator.FromHtml("#5EEAD4") : ThemeManager.Primary).ToArgb();
            Check(active.Font.Bold && !other.Font.Bold && active.ForeColor == (dark ? Color.White : ThemeManager.TextPrimary)
                && other.ForeColor != active.ForeColor && Underlined(active) && !Underlined(other)
                && active.Cursor == Cursors.Hand && active.FlatAppearance.BorderSize == 0,
                form.GetType().Name + " style " + code);
        }
        Option(form, current).PerformClick();
        void CheckBounds()
        {
            Application.DoEvents();
            Check(panel.Parent.ClientRectangle.Contains(panel.Bounds) &&
                !panel.Parent.Controls.OfType<Label>().Any(l => l.Visible && l.Bounds.IntersectsWith(panel.Bounds)),
                form.GetType().Name + " selector bounds " + form.Size);
        }
        CheckBounds();
        if (form.FormBorderStyle == FormBorderStyle.Sizable)
        {
            form.Size = form.MinimumSize;
            CheckBounds();
            form.Size = new Size(original.Width + 120, original.Height + 80);
            CheckBounds();
            form.Size = original;
        }
    }

    static void Capture(Form form, string file)
    {
        Application.DoEvents();
        using var image = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
        image.Save(Path.Combine(AppContext.BaseDirectory, file + ".png"));
    }

    static void Page(Form portal, string english, string turkish)
    {

        Option(portal, "ENG").PerformClick();
        var button = Children(portal).OfType<Button>().Single(x => x.Text == english);
        button.PerformClick();
        var user = SessionManager.CurrentUser;
        Option(portal, "TR").PerformClick();
        Check(button.Text == turkish && Children(portal).OfType<Label>().Any(l => l.Text == turkish)
            && SessionManager.CurrentUser == user, portal.GetType().Name + " " + english);
        Capture(portal, portal.GetType().Name + english);
    }

    public static void Run()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        string prefs = path + ".txt";
        Func<SqliteConnection> factory = () => new(new SqliteConnectionStringBuilder
            { DataSource = path, Pooling = false, ForeignKeys = true }.ConnectionString);
        try
        {
            var asm = typeof(AppServices).Assembly;
            var lang = asm.GetType("DentaCare.Helpers.Language");
            void Load() => lang.GetMethod("Load").Invoke(null, new object[] { prefs });
            Load();
            using var login = new LoginForm();
            login.Show();
            VerifySelector(login);
            Check(Option(login, "ENG").Font.Bold && login.Text.EndsWith("Sign In"), "English default");
            var username = Children(login).OfType<TextBox>().Single(x => !x.UseSystemPasswordChar);
            username.Text = "Pending";
            Option(login, "TR").PerformClick();
            Check(login.Text.EndsWith("Giriş") && username.Text == "Pending", "login TR preserves input");
            Capture(login, "login");
            Option(login, "ENG").PerformClick();
            Check(login.Text.EndsWith("Sign In") && username.Text == "Pending", "login ENG");
            Option(login, "TR").PerformClick();
            login.Hide();
            Load();
            using var again = new LoginForm();
            Check(Option(again, "TR").Font.Bold && File.ReadAllText(prefs) == "TR", "saved preference");

            var map = (Dictionary<string, string>)lang.GetField("Turkish", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            Check(map.Values.All(x => !string.IsNullOrWhiteSpace(x)) &&
                Enum.GetNames<AppointmentStatus>().All(map.ContainsKey), "catalog and all status keys");
            foreach (var pair in map)
                CheckFormat(pair.Key, pair.Value);

            asm.GetType("DentaCare.Data.DatabaseInitializer").GetMethod("Initialize", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { factory });
            var seed = asm.GetType("DentaCare.Data.DatabaseSeeder");
            var seeder = Activator.CreateInstance(seed, factory);
            var missing = seed.GetMethod("GetMissingDentists").Invoke(seeder, null);
            using (var setup = (Form)Activator.CreateInstance(asm.GetType("DentaCare.Forms.Auth.InitialSetupForm"), seeder, missing))
            {
                setup.Show(); VerifySelector(setup);
                Check(setup.Text.Contains("Kurulumu") && Children(setup).Any(x => x.Text.Contains("Ortodonti")), "setup");
                Capture(setup, "setup");
            }
            string pw = Guid.NewGuid().ToString();
            seed.GetMethod("CompleteSetup").Invoke(seeder, new object[] { new Dictionary<string,string>
                { ["kaankuyucak"] = pw, ["aysenuratmaca"] = pw } });
            asm.GetType("DentaCare.Program").GetMethod("InitializeServices", BindingFlags.NonPublic | BindingFlags.Static)
                .Invoke(null, new object[] { factory });
            using (var register = new RegisterForm())
            {
                register.Show();
                var show = Children(register).OfType<Button>().Where(b => b.Text == "Göster").ToList();
                show.First().PerformClick();
                Check(show.Count == 2 && show[0].Text == "Gizle" && show[1].Text == "Göster", "password buttons");
                Children(register).OfType<TextBox>().Single(x => x.MaxLength == 20).Text = "kaankuyucak";
                Check(Children(register).Any(x => x.Text.Contains("Öneriler")), "registration duplicate");
                Capture(register, "registration");
            }

            int d = Auth.Login("kaankuyucak", pw).Data.Id;
            var day = DateTime.Today.AddDays(1);
            int slot = AppServices.Availability.AddSlot(d, day.AddHours(10), day.AddHours(11)).Data.Id;
            AppServices.Availability.AddSlot(d, day.AddHours(11), day.AddHours(12));
            Auth.Logout();
            int p = Auth.RegisterPatient("patient.test", pw, "Dashboard", "demo@example.com", "").Data.Id;
            Auth.Login("patient.test", pw);
            var visit = Appointments.BookAppointment(p, slot, "Pending").Data;
            Check(visit.Status == AppointmentStatus.Pending && !Appointments.ApproveAppointment(visit.Id, d).Success, "patient role");
            using (var patient = new PatientMainForm())
            {
                patient.Show(); VerifySelector(patient);
                Page(patient, "Dashboard", "Genel Bakış");
                Page(patient, "Book Appointment", "Randevu Al");
                var notes = Children(patient).OfType<TextBox>().Single(x => x.Multiline);
                notes.Text = "Completed";
                var dentist = Children(patient).OfType<ComboBox>().First(x => x.SelectedItem is DentistProfile);
                dentist.SelectedItem = dentist.Items.Cast<DentistProfile>().Single(x => x.UserId == d);
                var selected = dentist.SelectedItem;
                var slotButton = Children(patient).OfType<Button>().Single(x => x.Enabled && x.Tag is Availability);
                slotButton.PerformClick();
                Option(patient, "ENG").PerformClick();
                Check(notes.Text == "Completed" && selected == dentist.SelectedItem, "notes and doctor preserved");
                Check(!slotButton.IsDisposed && Children(patient).Any(x => x.Text.StartsWith("Selected Slot: 2") ||
                    x.Text.StartsWith("Selected Slot: ") && !x.Text.EndsWith("None")), "slot preserved");
                Page(patient, "My Appointments", "Randevularım");
                var grid = Children(patient).OfType<DataGridView>().Single();
                var filter = Children(patient).OfType<ComboBox>().Single(x => x.Items.Contains("Pending"));
                filter.SelectedItem = "Pending";
                Check(filter.GetItemText(filter.SelectedItem) == "Bekliyor" && grid.Rows.Count == 1 &&
                    grid.Rows[0].Cells["Status"].FormattedValue.ToString() == "Bekliyor", "translated status");
                Option(patient, "ENG").PerformClick();
                Check(filter.SelectedItem.ToString() == "Pending" && grid.Rows[0].Cells["Status"].Value.ToString() == "Pending",
                    "filter preserves internal status");
                Page(patient, "Treatment History", "Tedavi Geçmişi");
                Page(patient, "My Profile", "Profilim");
                Check(Children(patient).OfType<TextBox>().Any(t => t.Text == "Dashboard"), "user data unchanged");
                var toggle = Children(patient).OfType<Button>().First(b => b.Text == "Göster");
                toggle.PerformClick();
                Option(patient, "ENG").PerformClick();
                Check(toggle.Text == "Hide", "profile visibility preserved");
                Option(patient, "TR").PerformClick();
                using var reschedule = new RescheduleAppointmentForm(visit);
                reschedule.Show();
                Check(reschedule.Text.Contains("Değiştir"), "rescheduling");
                Capture(reschedule, "reschedule");
            }
            Auth.Logout();
            Auth.Login("kaankuyucak", pw);
            Check(Appointments.ApproveAppointment(visit.Id, d).Success && !Appointments.CompleteAppointment(visit.Id, d).Success,
                "confirmed and early guard");
            using (var db = factory())
            {
                db.Open();
                using var cmd = db.CreateCommand();
                cmd.CommandText = "UPDATE Availability SET SlotStart=$start, SlotEnd=$end WHERE Id=$id";
                cmd.Parameters.AddWithValue("$start", DateTime.Now.AddMinutes(-5));
                cmd.Parameters.AddWithValue("$end", DateTime.Now.AddMinutes(55));
                cmd.Parameters.AddWithValue("$id", slot);
                cmd.ExecuteNonQuery();
            }
            Check(Appointments.CompleteAppointment(visit.Id, d).Success &&
                Treatments.SaveTreatment(d, visit.Id, "Pending", "All", "Dashboard").Success, "complete and treat");
            using var doctor = new DentistMainForm();
            doctor.Show(); VerifySelector(doctor);
            Page(doctor, "Dashboard", "Genel Bakış");
            Page(doctor, "Appointments", "Randevular");
            Page(doctor, "Patients", "Hastalar");
            Page(doctor, "Schedule", "Çalışma Saatleri");
            Page(doctor, "Treatments", "Tedaviler");
            var draft = Children(doctor).OfType<TextBox>().Single(t => t.Multiline);
            draft.Text = "Draft";
            Option(doctor, "ENG").PerformClick();
            Check(draft.Text == "Draft", "treatment draft preserved");
            Page(doctor, "Reports", "Raporlar");
            Check(Reports.GetTreatmentBreakdown(d).Single().Label == "Pending" &&
                Reports.GetStatusBreakdown(d).Single(x => x.Label == "Completed").Value == 1, "report keys and procedure");
            Check(Treatments.GetDentistTreatments(d).Single().Notes == "Dashboard" &&
                Appointments.GetDentistAppointments(d).Single().Reason == "Pending", "clinical notes and reason");
        }
        finally
        {
            File.Delete(path);
            File.Delete(prefs);
        }
    }

    static void CheckFormat(string key, string translation)
    {
        var args = new object[] { "__arg0__", "__arg1__" };
        foreach (var arg in args)
            if (string.Format(key, args).Contains((string)arg) != string.Format(translation, args).Contains((string)arg))
                throw new Exception(key);
    }
}
