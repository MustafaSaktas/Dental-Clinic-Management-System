using DentaCare.Data;
using DentaCare.Forms.Auth;
using DentaCare.Helpers;
using DentaCare.Repositories;
using DentaCare.Services;
using Microsoft.Data.Sqlite;

namespace DentaCare;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Language.Load(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DentaCare", "language.txt"));
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            string message = e.Exception is SqliteException or IOException or UnauthorizedAccessException
                ? "Cannot read local data. Check database access and try again."
                : "The operation could not be completed. Please try again.";
            MessageBox.Show(Language.Text(message), "DentaCare", MessageBoxButtons.OK, MessageBoxIcon.Error);
        };

        try
        {
            if (!InitializeServices(Database.CreateConnection))
                return;
        }
        catch (DatabaseSeeder.SetupException ex)
        {
            MessageBox.Show(ex.Message, Language.Text("DentaCare - Clinic Setup"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError($"Startup failed: {ex.GetType().Name}");
            MessageBox.Show(
                Language.Text("DentaCare could not prepare its local database. Check your disk space and folder permissions, then restart the application. If the problem continues, contact support."),
                Language.Text("DentaCare - Startup Error"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        Application.Run(new LoginForm());
    }

    internal static bool InitializeServices(Func<SqliteConnection> createConnection)
    {
        DatabaseInitializer.Initialize(createConnection);

        var seeder = new DatabaseSeeder(createConnection);
        var missing = seeder.GetMissingDentists();
        if (missing.Count > 0)
        {
            using var setup = new InitialSetupForm(seeder, missing);
            if (setup.ShowDialog() != DialogResult.OK)
                return false;
        }

        var appointments = new AppointmentRepository(createConnection);
        var appointmentService = new AppointmentService(appointments);
        var treatmentService = new TreatmentService(new TreatmentRepository(createConnection), appointments);

        AppServices.Configure(
            new AuthService(new UserRepository(createConnection)),
            new DentistService(new DentistRepository(createConnection)),
            new AvailabilityService(new AvailabilityRepository(createConnection)),
            appointmentService,
            treatmentService,
            new ReportService(appointmentService, treatmentService));
        return true;
    }
}
