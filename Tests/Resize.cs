using DentaCare.Controls.Patient;
using DentaCare.Controls.Shared;
using DentaCare.Controls.Dentist;
using DentaCare.Helpers;
using DentaCare.Models;
using DentaCare.Repositories;
using Microsoft.Data.Sqlite;
using System.Reflection;
using static DentaCare.Helpers.AppServices;
static class ResizeTests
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
            var seeder = Activator.CreateInstance(seed, new object[] { factory });
            var missing = seed.GetMethod("GetMissingDentists").Invoke(seeder, null);
            foreach (string name in new[] { "LoginForm", "RegisterForm", "InitialSetupForm" })
            {
                using var f = (Form)Activator.CreateInstance(asm.GetType("DentaCare.Forms.Auth." + name), name == "InitialSetupForm" ? new object[] { seeder, missing } : Array.Empty<object>());
                Check(!f.MaximizeBox && f.FormBorderStyle is FormBorderStyle.FixedSingle or FormBorderStyle.FixedDialog, name);
            }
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
            IEnumerable<Control> All(Control c) => c.Controls.Cast<Control>().SelectMany(x => All(x).Prepend(x));
            void Run(UserControl c, int expected)
            {
                using (c)
                {
                    Display(c); c.GetType().GetMethod("RefreshData").Invoke(c, null); Application.DoEvents();
                    var panels = All(c).OfType<Panel>().Where(x => x.GetType() == typeof(Panel) || x is FlowLayoutPanel).ToList();
                    int count = 0;
                    foreach (var panel in panels)
                    {
                        using var bmp = new Bitmap(panel.Width, panel.Height);
                        panel.DrawToBitmap(bmp, panel.ClientRectangle);
                        if (bmp.GetPixel(0, 0).ToArgb() != ThemeManager.Border.ToArgb()) continue;
                        count++;
                        int full = 0;
                        panel.Invalidated += (_, e) => { if (e.InvalidRect.Contains(panel.ClientRectangle)) full++; };
                        panel.Tag = (Func<int>)(() => full);
                    }
                    for (int i = 0; i < 2; i++)
                        foreach (var sz in new[] { new Size(980, 640), new Size(980, 730), new Size(770, 530), new Size(870, 530), new Size(836, 610) })
                        {
                            host.ClientSize = sz; Application.DoEvents();
                            foreach (var x in panels.Where(x => x.Tag is Func<int>))
                            {
                                using var b = new Bitmap(x.Width, x.Height); x.DrawToBitmap(b, x.ClientRectangle);
                                if (b.GetPixel(x.ClientSize.Width - 1, x.ClientSize.Height - 1).ToArgb() != ThemeManager.Border.ToArgb()) throw new Exception(c.Name + " corner");
                            }
                        }
                    int active = panels.Count(x => x.Tag is Func<int> f && f() > 0);
                    Check(count == expected && active == expected, c.GetType().Name);
                }
            }
            Run(new PatientDashboardControl(() => { }, () => { }), 6); Run(new BookAppointmentControl(() => { }), 2); Run(new MyAppointmentsControl(), 1); Run(new TreatmentHistoryControl(), 2); Run(new MyProfileControl(() => { }), 2);
            Login("aysenuratmaca");
            Run(new DentistDashboardControl(), 5); Run(new AppointmentManagementControl(), 1); Run(new PatientManagementControl(), 2); Run(new TreatmentManagementControl(), 2); Run(new ScheduleManagementControl(), 2); Run(new ReportsControl(), 3);
        }
        finally { File.Delete(path); }
    }
}
