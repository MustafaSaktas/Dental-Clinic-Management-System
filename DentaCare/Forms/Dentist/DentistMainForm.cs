using DentaCare.Controls.Dentist;
using DentaCare.Forms.Shared;
using DentaCare.Helpers;

namespace DentaCare.Forms.Dentist;

public class DentistMainForm : BasePortalForm
{
    public DentistMainForm()
        : base(
            windowTitle: "DentaCare - Dentist Portal",
            portalSubtitle: "DENTIST PORTAL",
            userBadgeText: BuildDentistBadge())
    {
        var dashboard = new DentistDashboardControl();
        var appointments = new AppointmentManagementControl();
        var patients = new PatientManagementControl();
        var treatments = new TreatmentManagementControl();
        var schedule = new ScheduleManagementControl();
        var reports = new ReportsControl();

        RegisterPages(
            ("Dashboard", "Dashboard", dashboard, dashboard.RefreshData),
            ("Appointments", "Appointments", appointments, appointments.RefreshData),
            ("Patients", "Patients", patients, patients.RefreshData),
            ("Treatments", "Treatments", treatments, treatments.RefreshData),
            ("Schedule", "Schedule", schedule, schedule.RefreshData),
            ("Reports", "Reports", reports, reports.RefreshData));

        LocalizeBadge(BuildDentistBadge);
        NavigateTo("Dashboard");
    }

    private static string BuildDentistBadge()
    {
        string name = SessionManager.CurrentUser?.FullName ?? "Dentist";
        var profile = SessionManager.CurrentUser != null
            ? AppServices.Dentists.GetDentistProfile(SessionManager.CurrentUser.Id)
            : null;
        return string.IsNullOrWhiteSpace(profile?.Room) ? name : Language.Format("{0} • Room {1}", name, profile.Room);
    }
}
