using DentaCare.Controls.Patient;
using DentaCare.Forms.Shared;
using DentaCare.Helpers;

namespace DentaCare.Forms.Patient;

public class PatientMainForm : BasePortalForm
{
    public PatientMainForm()
        : base(
            windowTitle: "DentaCare - Patient Portal",
            portalSubtitle: "PATIENT PORTAL",
            userBadgeText: SessionManager.CurrentUser?.FullName ?? "Patient")
    {
        var dashboard = new PatientDashboardControl(() => NavigateTo("Book"), () => NavigateTo("Appointments"));
        var bookAppointment = new BookAppointmentControl(() => NavigateTo("Appointments"));
        var myAppointments = new MyAppointmentsControl();
        var treatmentHistory = new TreatmentHistoryControl();
        var myProfile = new MyProfileControl(() =>
            SetUserBadgeText(SessionManager.CurrentUser?.FullName ?? "Patient"));

        RegisterPages(
            ("Dashboard", "Dashboard", dashboard, dashboard.RefreshData),
            ("Book", "Book Appointment", bookAppointment, bookAppointment.RefreshData),
            ("Appointments", "My Appointments", myAppointments, myAppointments.RefreshData),
            ("Treatments", "Treatment History", treatmentHistory, treatmentHistory.RefreshData),
            ("Profile", "My Profile", myProfile, myProfile.RefreshData));

        NavigateTo("Dashboard");
    }
}
