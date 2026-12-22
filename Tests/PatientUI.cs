using DentaCare.Controls.Patient;
using DentaCare.Controls.Shared;
using DentaCare.Controls.Dentist;
using DentaCare.Helpers;
using DentaCare.Models;
using DentaCare.Repositories;
using Microsoft.Data.Sqlite;
using System.Reflection;
using static DentaCare.Helpers.AppServices;
static class PatientUITests
{
    static T Field<T>(object c, string n) => (T)c.GetType().GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(c);
    static void Check(bool ok, string name) { if (!ok) throw new Exception(name); Console.WriteLine("PASS " + name); }
    static void Capture(Control c, string n)
    {
        Application.DoEvents();
        using var image = new Bitmap(c.Width, c.Height);
        c.DrawToBitmap(image, c.ClientRectangle);
        image.Save(Path.Combine(AppContext.BaseDirectory, n + ".png"));
    }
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
            var day = DateTime.Today.AddDays(1);
            int Slot(int h) => AppServices.Availability.AddSlot(d, day.AddHours(h), day.AddHours(h + 1)).Data.Id;
            int last = Slot(14), first = Slot(9), second = Slot(10), third = Slot(11);
            Login("test.other");
            int booked = Appointments.BookAppointment(q, second, "private").Data.Id;
            int rejected = Appointments.BookAppointment(q, third, "private").Data.Id;
            Login("aysenuratmaca"); Appointments.RejectAppointment(rejected, d);
            Login("test.user");
            using var book = new BookAppointmentControl(() => { });
            Display(book); book.RefreshData();
            var picker = Field<ComboBox>(book, "_cmbDentist");
            picker.SelectedIndex = picker.Items.Cast<DentistProfile>().ToList().FindIndex(x => x.UserId == d);
            var flow = Field<FlowLayoutPanel>(book, "_slotFlow");
            var reason = Field<TextBox>(book, "_txtReason");
            var buttons = flow.Controls.OfType<Button>().ToArray();
            Check(buttons.Length == 4 && buttons.Select(x => ((DentaCare.Models.Availability)x.Tag).Id).SequenceEqual(new[] { first, second, third, last }), "chronological full list");
            Check(!buttons[1].Enabled && buttons[2].Enabled && buttons.All(x => !x.Text.Contains("Private")), "booked, rejected, private");
            buttons[1].PerformClick(); Check(Field<object>(book, "_selectedSlot") == null, "disabled");
            buttons[0].PerformClick(); Check(Field<DentaCare.Models.Availability>(book, "_selectedSlot").Id == first, "select available");
            Check(!Appointments.BookAppointment(p, second, "test").Success, "double booking");
            picker.Focus(); Application.DoEvents();
            Check(reason.Parent.BackColor == ThemeManager.TextMuted && reason.PlaceholderText.Length > 0, "reason idle and placeholder");
            Capture(book, "book");
            reason.Focus(); Application.DoEvents(); Check(reason.Parent.BackColor == ThemeManager.Primary, "focus");
            Login("test.other"); Appointments.CancelAppointment(booked, q);
            Login("test.user"); book.RefreshData(); Check(flow.Controls.OfType<Button>().All(x => x.Enabled), "cancel reopen");
            using var profile = new MyProfileControl(() => { });
            Display(profile); profile.RefreshData();
            var fields = new[] { "_txtCurrentPass", "_txtNewPass", "_txtConfirmPass" }.Select(x => Field<TextBox>(profile, x)).ToArray();
            var toggles = fields[0].Parent.Controls.OfType<Button>().Where(x => x.Text == "Show").OrderBy(x => x.Top).ToArray();
            Check(toggles.Length == 3 && fields.All(x => x.UseSystemPasswordChar), "three masked");
            for (int i = 0; i < 3; i++)
            {
                toggles[i].PerformClick(); Check(!fields[i].UseSystemPasswordChar && fields.Count(x => !x.UseSystemPasswordChar) == 1 && toggles[i].Text == "Hide", "toggle " + i);
                toggles[i].PerformClick();
            }
            toggles[0].PerformClick(); profile.RefreshData(); Check(fields.All(x => x.UseSystemPasswordChar), "refresh resets");
            Capture(profile, "profile");
            var update = fields[0].Parent.Controls.OfType<Button>().Single(x => x.Text == "Update Password");
            fields[0].Text = pw;
            foreach (int length in new[] { 4, 7 })
            {
                fields[1].Text = fields[2].Text = pw[..length];
                update.PerformClick();
                Check(fields[0].Text == pw && Auth.Login("test.user", pw).Success,
                    "profile rejects short password " + length);
            }
            fields[1].Text = pw[..8];
            fields[2].Text = pw[..9];
            update.PerformClick();
            Check(fields[0].Text == pw && Auth.Login("test.user", pw).Success, "profile mismatch retains password");
            fields[2].Text = fields[1].Text;
            toggles[1].PerformClick();
            update.PerformClick();
            Check(fields.All(x => x.UseSystemPasswordChar && x.Text == "") &&
                toggles.All(x => x.Text == "Show") && Auth.Login("test.user", pw[..8]).Success,
                "profile eight character update clears and masks");
            Login("aysenuratmaca");
            using var reports = new ReportsControl(); Display(reports); reports.RefreshData(); Capture(reports, "reports");
            using var chart = new BarChartControl { ChartTitle = "Treatments by Procedure" };
            host.ClientSize = new Size(350, 240); Display(chart);
            chart.SetData([]); Capture(chart, "empty");
            chart.SetData([new("Tooth Extraction", 1), new("Cleaning", 0)]); Capture(chart, "one");
            chart.SetData([new("Tooth Extraction", 0), new("Cleaning", 0)]); Capture(chart, "zero");
            chart.SetData([new("Tooth Extraction", 5), new("Root Canal Treatment", 2), new("Dental Examination", 1), new("Filling", 3)]); Capture(chart, "many");
            Check(chart.HorizontalScroll.Visible, "overflow scroll");
            chart.AutoScrollPosition = new Point(500, 0); Capture(chart, "end");
            Check(chart.AutoScrollPosition.X < 0, "scroll to end");
        }
        finally { File.Delete(path); }
    }
}
