using DentaCare.Services.Interfaces;

namespace DentaCare.Helpers;

/// <summary>
/// Central service container used by all Forms and UserControls.
/// Backend developer only needs to swap Mock* implementations in Program.cs
/// with real SQLite-backed services implementing these same interfaces.
/// </summary>
public static class AppServices
{
    public static IAuthService Auth { get; private set; } = null!;
    public static IDentistService Dentists { get; private set; } = null!;
    public static IAvailabilityService Availability { get; private set; } = null!;
    public static IAppointmentService Appointments { get; private set; } = null!;
    public static ITreatmentService Treatments { get; private set; } = null!;
    public static IReportService Reports { get; private set; } = null!;

    public static void Configure(
        IAuthService auth,
        IDentistService dentists,
        IAvailabilityService availability,
        IAppointmentService appointments,
        ITreatmentService treatments,
        IReportService reports)
    {
        Auth = auth;
        Dentists = dentists;
        Availability = availability;
        Appointments = appointments;
        Treatments = treatments;
        Reports = reports;
    }
}
