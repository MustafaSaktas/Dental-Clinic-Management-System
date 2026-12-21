using DentaCare.Forms.Auth;
using DentaCare.Helpers;
using DentaCare.Services.Mock;

namespace DentaCare;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Register services.
        // BACKEND TEAM: Replace these Mock* instances with your SQLite-backed
        // implementations of IAuthService, IDentistService, IAvailabilityService,
        // IAppointmentService, ITreatmentService, and IReportService.
        var mockStore = new MockDataStore();
        var authService = new MockAuthService(mockStore);
        var dentistService = new MockDentistService(mockStore);
        var availabilityService = new MockAvailabilityService(mockStore);
        var appointmentService = new MockAppointmentService(mockStore);
        var treatmentService = new MockTreatmentService(mockStore);
        var reportService = new MockReportService(appointmentService, treatmentService);

        AppServices.Configure(
            authService,
            dentistService,
            availabilityService,
            appointmentService,
            treatmentService,
            reportService);

        Application.Run(new LoginForm());
    }
}
