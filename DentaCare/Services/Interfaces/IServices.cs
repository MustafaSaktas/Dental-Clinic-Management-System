using DentaCare.Models;

namespace DentaCare.Services.Interfaces;

public interface IAuthService
{
    ServiceResult<User> Login(string username, string password);
    ServiceResult<User> RegisterPatient(string username, string password, string fullName, string email, string phone);
    ServiceResult<User> UpdateProfile(int userId, string fullName, string email, string phone);
    ServiceResult ChangePassword(int userId, string currentPassword, string newPassword);
    void Logout();
}

public interface IDentistService
{
    IReadOnlyList<DentistProfile> GetAllDentists();
    DentistProfile? GetDentistProfile(int userId);
}

public interface IAvailabilityService
{
    IReadOnlyList<Availability> GetSlotsForDentist(int dentistId, DateTime? date = null);
    IReadOnlyList<Availability> GetAvailableSlots(int dentistId, DateTime date);
    ServiceResult<Availability> AddSlot(int dentistId, DateTime slotStart, DateTime slotEnd);
    ServiceResult DeleteSlot(int slotId, int dentistId);
}

public interface IAppointmentService
{
    IReadOnlyList<Appointment> GetPatientAppointments(int patientId, AppointmentStatus? statusFilter = null);
    IReadOnlyList<Appointment> GetDentistAppointments(int dentistId, AppointmentStatus? statusFilter = null);
    IReadOnlyList<PatientOverview> GetPatientsForDentist(int dentistId, string? search = null);
    ServiceResult<Appointment> BookAppointment(int patientId, int slotId, string reason);
    ServiceResult RescheduleAppointment(int appointmentId, int patientId, int newSlotId, string reason);
    ServiceResult CancelAppointment(int appointmentId, int patientId);
    ServiceResult ApproveAppointment(int appointmentId, int dentistId);
    ServiceResult RejectAppointment(int appointmentId, int dentistId);
    ServiceResult CompleteAppointment(int appointmentId, int dentistId);
}

public interface ITreatmentService
{
    IReadOnlyList<Treatment> GetPatientTreatments(int patientId);
    IReadOnlyList<Treatment> GetDentistTreatments(int dentistId);
    Treatment? GetTreatmentByAppointment(int appointmentId);
    ServiceResult<Treatment> SaveTreatment(int dentistId, int appointmentId, string procedureName, string toothNumber, string notes);
    ServiceResult DeleteTreatment(int treatmentId, int dentistId);
}

public interface IReportService
{
    PatientDashboardSummary GetPatientDashboardSummary(int patientId);
    DentistDashboardSummary GetDentistDashboardSummary(int dentistId);
    IReadOnlyList<ChartDataPoint> GetWeeklyAppointmentStats(int dentistId);
    IReadOnlyList<ChartDataPoint> GetStatusBreakdown(int dentistId);
    IReadOnlyList<ChartDataPoint> GetTreatmentBreakdown(int dentistId);
}
