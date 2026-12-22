using DentaCare.Models;
using DentaCare.Services.Interfaces;

namespace DentaCare.Services.Mock;

public class MockTreatmentService(MockDataStore store) : ITreatmentService
{
    public IReadOnlyList<Treatment> GetPatientTreatments(int patientId)
    {
        var apptIds = store.Appointments.Where(a => a.PatientId == patientId).Select(a => a.Id).ToHashSet();
        return store.Treatments
            .Where(t => apptIds.Contains(t.AppointmentId))
            .Select(store.HydrateTreatment)
            .OrderByDescending(t => t.AppointmentDate)
            .ToList();
    }

    public IReadOnlyList<Treatment> GetDentistTreatments(int dentistId)
    {
        var slotIds = store.Availabilities.Where(s => s.DentistId == dentistId).Select(s => s.Id).ToHashSet();
        var apptIds = store.Appointments.Where(a => slotIds.Contains(a.SlotId)).Select(a => a.Id).ToHashSet();
        return store.Treatments
            .Where(t => apptIds.Contains(t.AppointmentId))
            .Select(store.HydrateTreatment)
            .OrderByDescending(t => t.AppointmentDate)
            .ToList();
    }

    public Treatment? GetTreatmentByAppointment(int appointmentId)
    {
        var t = store.Treatments.FirstOrDefault(x => x.AppointmentId == appointmentId);
        return t is null ? null : store.HydrateTreatment(t);
    }

    public ServiceResult<Treatment> SaveTreatment(int dentistId, int appointmentId, string procedureName, string toothNumber, string notes)
    {
        var appt = store.Appointments.FirstOrDefault(a => a.Id == appointmentId);
        if (appt is null)
            return ServiceResult<Treatment>.Fail("Appointment not found.");

        var slot = store.Availabilities.FirstOrDefault(s => s.Id == appt.SlotId);
        if (slot is null || slot.DentistId != dentistId)
            return ServiceResult<Treatment>.Fail("You are not authorized to record a treatment for this appointment.");

        if (appt.Status != AppointmentStatus.Completed)
            return ServiceResult<Treatment>.Fail("Treatments can only be recorded for completed appointments.");

        var existing = store.Treatments.FirstOrDefault(t => t.AppointmentId == appointmentId);
        if (existing is null)
        {
            existing = new Treatment
            {
                Id = store.NextTreatmentId(),
                AppointmentId = appointmentId,
                ProcedureName = procedureName.Trim(),
                ToothNumber = toothNumber.Trim(),
                Notes = notes.Trim(),
                CreatedAt = DateTime.Now
            };
            store.Treatments.Add(existing);
            return ServiceResult<Treatment>.Ok(store.HydrateTreatment(existing), "Treatment record added.");
        }

        existing.ProcedureName = procedureName.Trim();
        existing.ToothNumber = toothNumber.Trim();
        existing.Notes = notes.Trim();
        return ServiceResult<Treatment>.Ok(store.HydrateTreatment(existing), "Treatment record updated.");
    }

    public ServiceResult DeleteTreatment(int treatmentId, int dentistId)
    {
        var existing = store.Treatments.FirstOrDefault(t => t.Id == treatmentId);
        if (existing is null)
            return ServiceResult.Fail("Treatment record not found.");

        var appt = store.Appointments.FirstOrDefault(a => a.Id == existing.AppointmentId);
        var slot = appt != null ? store.Availabilities.FirstOrDefault(s => s.Id == appt.SlotId) : null;
        if (slot is null || slot.DentistId != dentistId)
            return ServiceResult.Fail("You are not authorized to delete this treatment.");

        store.Treatments.Remove(existing);
        return ServiceResult.Ok("Treatment record deleted.");
    }
}
