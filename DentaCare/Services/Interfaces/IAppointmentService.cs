using DentaCare.Models;

namespace DentaCare.Services.Interfaces;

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
