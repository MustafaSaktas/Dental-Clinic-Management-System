using DentaCare.Helpers;
using DentaCare.Models;
using DentaCare.Repositories;
using DentaCare.Services.Interfaces;
using Microsoft.Data.Sqlite;

namespace DentaCare.Services;

public class TreatmentService(TreatmentRepository treatments, AppointmentRepository appointments) : ITreatmentService
{
    private const string AccessError = "Only the treating dentist can manage this record.";
    private const string DatabaseError = "Unable to update treatment records. Please try again.";

    private static bool IsCurrentUser(int id, UserRole role) =>
        SessionManager.CurrentUser is { IsActive: true } user && user.Id == id && user.Role == role;

    public IReadOnlyList<Treatment> GetPatientTreatments(int patientId)
    {
        // The dentist's patient panel shows only treatments by that dentist.
        if (SessionManager.CurrentUser is { IsActive: true, Role: UserRole.Dentist } dentist)
            return treatments.GetForDentist(dentist.Id, patientId);

        return IsCurrentUser(patientId, UserRole.Patient) ? treatments.GetForPatient(patientId) : [];
    }

    public IReadOnlyList<Treatment> GetDentistTreatments(int dentistId) =>
        IsCurrentUser(dentistId, UserRole.Dentist) ? treatments.GetForDentist(dentistId) : [];

    public Treatment? GetTreatmentByAppointment(int appointmentId)
    {
        var user = SessionManager.CurrentUser;
        if (user is null || !user.IsActive)
            return null;

        return treatments.GetByAppointment(appointmentId, user.Id, user.Role);
    }

    public ServiceResult<Treatment> SaveTreatment(int dentistId, int appointmentId, string procedureName,
        string toothNumber, string notes)
    {
        if (!IsCurrentUser(dentistId, UserRole.Dentist))
            return ServiceResult<Treatment>.Fail(AccessError);
        if (string.IsNullOrWhiteSpace(procedureName))
            return ServiceResult<Treatment>.Fail("Please enter a procedure name.");

        try
        {
            var appointment = appointments.GetById(appointmentId, dentistId, UserRole.Dentist);
            if (appointment is null)
                return ServiceResult<Treatment>.Fail("Appointment not found or access denied.");
            if (appointment.Status != AppointmentStatus.Completed)
                return ServiceResult<Treatment>.Fail("Treatments require a completed appointment.");
            if (appointment.SlotStart > DateTime.Now)
                return ServiceResult<Treatment>.Fail("Treatment cannot be saved before the appointment starts.");

            var treatment = new Treatment
            {
                AppointmentId = appointment.Id,
                PatientName = appointment.PatientName,
                DentistName = appointment.DentistName,
                AppointmentDate = appointment.SlotStart,
                ProcedureName = procedureName.Trim(),
                ToothNumber = toothNumber?.Trim() ?? "",
                Notes = notes?.Trim() ?? ""
            };
            return treatments.Save(dentistId, treatment)
                ? ServiceResult<Treatment>.Ok(treatment, "Treatment record saved.")
                : ServiceResult<Treatment>.Fail("Appointment is no longer available.");
        }
        catch (SqliteException)
        {
            return ServiceResult<Treatment>.Fail(DatabaseError);
        }
    }

    public ServiceResult DeleteTreatment(int treatmentId, int dentistId)
    {
        if (!IsCurrentUser(dentistId, UserRole.Dentist))
            return ServiceResult.Fail(AccessError);

        try
        {
            return treatments.Delete(treatmentId, dentistId)
                ? ServiceResult.Ok("Treatment record deleted.")
                : ServiceResult.Fail("Treatment record not found or access denied.");
        }
        catch (SqliteException)
        {
            return ServiceResult.Fail(DatabaseError);
        }
    }
}
