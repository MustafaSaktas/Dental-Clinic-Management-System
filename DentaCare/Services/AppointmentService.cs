using DentaCare.Helpers;
using DentaCare.Models;
using DentaCare.Repositories;
using DentaCare.Services.Interfaces;
using Microsoft.Data.Sqlite;

namespace DentaCare.Services;

public class AppointmentService(AppointmentRepository appointments) : IAppointmentService
{
    private const string AccessError = "Please sign in to your own account.";
    private const string DatabaseError = "Unable to save the appointment. Please try again.";

    private static bool IsCurrentUser(int id, UserRole role) =>
        SessionManager.CurrentUser is { IsActive: true } user && user.Id == id && user.Role == role;

    public IReadOnlyList<Appointment> GetPatientAppointments(int patientId, AppointmentStatus? statusFilter = null)
    {
        if (!IsCurrentUser(patientId, UserRole.Patient))
            return [];

        return appointments.GetForPatient(patientId, statusFilter);
    }

    public IReadOnlyList<Appointment> GetDentistAppointments(int dentistId, AppointmentStatus? statusFilter = null)
    {
        if (!IsCurrentUser(dentistId, UserRole.Dentist))
            return [];

        return appointments.GetForDentist(dentistId, statusFilter);
    }

    public IReadOnlyList<PatientOverview> GetPatientsForDentist(int dentistId, string? search = null)
    {
        if (!IsCurrentUser(dentistId, UserRole.Dentist))
            return [];

        string term = search?.Trim() ?? "";
        return appointments.GetPatients(dentistId)
            .Where(p => p.FullName.Contains(term, StringComparison.OrdinalIgnoreCase)
                     || p.Email.Contains(term, StringComparison.OrdinalIgnoreCase)
                     || p.Phone.Contains(term, StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.FullName)
            .ToList();
    }

    public ServiceResult<Appointment> BookAppointment(int patientId, int slotId, string reason) =>
        SaveAppointment(patientId, slotId, reason);

    public ServiceResult RescheduleAppointment(int appointmentId, int patientId, int newSlotId, string reason)
    {
        var result = SaveAppointment(patientId, newSlotId, reason, appointmentId);
        return result.Success
            ? ServiceResult.Ok("Appointment updated and sent for confirmation.")
            : ServiceResult.Fail(result.Message);
    }

    private ServiceResult<Appointment> SaveAppointment(int patientId, int slotId, string reason, int? appointmentId = null)
    {
        if (!IsCurrentUser(patientId, UserRole.Patient))
            return ServiceResult<Appointment>.Fail(AccessError);
        if (string.IsNullOrWhiteSpace(reason))
            return ServiceResult<Appointment>.Fail("Please enter a reason for your visit.");

        try
        {
            var saved = appointments.Save(patientId, slotId, reason, appointmentId);
            if (saved is null)
                return ServiceResult<Appointment>.Fail(
                    "Appointment unavailable. Select a free future slot that does not overlap your appointments.");

            return ServiceResult<Appointment>.Ok(saved, "Appointment request submitted.");
        }
        catch (SqliteException ex) when (ex.SqliteExtendedErrorCode == 2067)
        {
            return ServiceResult<Appointment>.Fail("This slot has already been booked.");
        }
        catch (SqliteException)
        {
            return ServiceResult<Appointment>.Fail(DatabaseError);
        }
    }

    public ServiceResult CancelAppointment(int appointmentId, int patientId) =>
        ChangeStatus(appointmentId, patientId, AppointmentStatus.Cancelled, "Appointment cancelled.");

    public ServiceResult ApproveAppointment(int appointmentId, int dentistId) =>
        ChangeStatus(appointmentId, dentistId, AppointmentStatus.Confirmed, "Appointment approved.");

    public ServiceResult RejectAppointment(int appointmentId, int dentistId) =>
        ChangeStatus(appointmentId, dentistId, AppointmentStatus.Rejected, "Appointment rejected.");

    public ServiceResult CompleteAppointment(int appointmentId, int dentistId) =>
        ChangeStatus(appointmentId, dentistId, AppointmentStatus.Completed, "Appointment marked as completed.");

    private ServiceResult ChangeStatus(int id, int userId, AppointmentStatus target, string message)
    {
        var role = target == AppointmentStatus.Cancelled ? UserRole.Patient : UserRole.Dentist;
        if (!IsCurrentUser(userId, role))
            return ServiceResult.Fail(AccessError);

        try
        {
            if (target == AppointmentStatus.Completed)
            {
                var appointment = appointments.GetById(id, userId, role);
                if (appointment?.Status != AppointmentStatus.Confirmed)
                    return ServiceResult.Fail("Only confirmed appointments can be completed.");
                if (appointment.SlotStart > DateTime.Now)
                    return ServiceResult.Fail("This appointment cannot be completed before its scheduled start time.");
            }

            return appointments.ChangeStatus(id, userId, target)
                ? ServiceResult.Ok(message)
                : ServiceResult.Fail("Appointment not found or this status change is not allowed.");
        }
        catch (SqliteException)
        {
            return ServiceResult.Fail(DatabaseError);
        }
    }
}
