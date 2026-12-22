using DentaCare.Models;
using DentaCare.Services.Interfaces;

namespace DentaCare.Services.Mock;

public class MockAppointmentService(MockDataStore store) : IAppointmentService
{
    public IReadOnlyList<Appointment> GetPatientAppointments(int patientId, AppointmentStatus? statusFilter = null) =>
        store.Appointments
            .Where(a => a.PatientId == patientId)
            .Where(a => !statusFilter.HasValue || a.Status == statusFilter.Value)
            .Select(store.HydrateAppointment)
            .OrderByDescending(a => a.SlotStart)
            .ToList();

    public IReadOnlyList<Appointment> GetDentistAppointments(int dentistId, AppointmentStatus? statusFilter = null)
    {
        var dentistSlotIds = store.Availabilities
            .Where(s => s.DentistId == dentistId)
            .Select(s => s.Id)
            .ToHashSet();

        return store.Appointments
            .Where(a => dentistSlotIds.Contains(a.SlotId))
            .Where(a => !statusFilter.HasValue || a.Status == statusFilter.Value)
            .Select(store.HydrateAppointment)
            .OrderByDescending(a => a.SlotStart)
            .ToList();
    }

    public IReadOnlyList<PatientOverview> GetPatientsForDentist(int dentistId, string? search = null)
    {
        var dentistAppts = GetDentistAppointments(dentistId);
        var patientIds = dentistAppts.Select(a => a.PatientId).Distinct();

        return patientIds
            .Select(pid =>
            {
                var user = store.Users.FirstOrDefault(u => u.Id == pid);
                var appts = dentistAppts.Where(a => a.PatientId == pid).ToList();
                var completedApptIds = appts.Where(a => a.Status == AppointmentStatus.Completed).Select(a => a.Id).ToHashSet();
                return new PatientOverview(
                    PatientId: pid,
                    FullName: user?.FullName ?? "Unknown",
                    Email: user?.Email ?? "",
                    Phone: user?.Phone ?? "",
                    TotalAppointments: appts.Count,
                    CompletedTreatments: store.Treatments.Count(t => completedApptIds.Contains(t.AppointmentId)),
                    LastVisit: appts.Where(a => a.Status == AppointmentStatus.Completed).Select(a => (DateTime?)a.SlotStart).Max()
                );
            })
            .Where(p => string.IsNullOrWhiteSpace(search) ||
                        p.FullName.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase) ||
                        p.Email.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase) ||
                        p.Phone.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.FullName)
            .ToList();
    }

    public ServiceResult<Appointment> BookAppointment(int patientId, int slotId, string reason)
    {
        var slot = store.Availabilities.FirstOrDefault(s => s.Id == slotId);
        if (slot is null)
            return ServiceResult<Appointment>.Fail("Selected time slot was not found.");

        if (slot.SlotStart <= DateTime.Now)
            return ServiceResult<Appointment>.Fail("Cannot book an appointment in the past.");

        if (store.IsSlotActivelyBooked(slotId))
            return ServiceResult<Appointment>.Fail("This time slot is no longer available.");

        var appt = new Appointment
        {
            Id = store.NextAppointmentId(),
            PatientId = patientId,
            SlotId = slotId,
            Reason = reason.Trim(),
            Status = AppointmentStatus.Pending,
            CreatedAt = DateTime.Now
        };
        store.Appointments.Add(appt);
        return ServiceResult<Appointment>.Ok(store.HydrateAppointment(appt), "Appointment request submitted.");
    }

    public ServiceResult RescheduleAppointment(int appointmentId, int patientId, int newSlotId, string reason)
    {
        var appt = store.Appointments.FirstOrDefault(a => a.Id == appointmentId && a.PatientId == patientId);
        if (appt is null)
            return ServiceResult.Fail("Appointment not found.");

        if (appt.Status is not (AppointmentStatus.Pending or AppointmentStatus.Confirmed))
            return ServiceResult.Fail("Only pending or confirmed appointments can be updated.");

        var newSlot = store.Availabilities.FirstOrDefault(s => s.Id == newSlotId);
        if (newSlot is null || newSlot.SlotStart <= DateTime.Now)
            return ServiceResult.Fail("Please select a valid future time slot.");

        if (store.IsSlotActivelyBooked(newSlotId, appt.Id))
            return ServiceResult.Fail("The selected time slot is already booked.");

        appt.SlotId = newSlotId;
        appt.Reason = reason.Trim();
        appt.Status = AppointmentStatus.Pending;
        return ServiceResult.Ok("Appointment updated and sent for confirmation.");
    }

    public ServiceResult CancelAppointment(int appointmentId, int patientId)
    {
        var appt = store.Appointments.FirstOrDefault(a => a.Id == appointmentId && a.PatientId == patientId);
        if (appt is null)
            return ServiceResult.Fail("Appointment not found.");

        if (appt.Status is not (AppointmentStatus.Pending or AppointmentStatus.Confirmed))
            return ServiceResult.Fail("Only pending or confirmed appointments can be cancelled.");

        appt.Status = AppointmentStatus.Cancelled;
        return ServiceResult.Ok("Appointment cancelled.");
    }

    public ServiceResult ApproveAppointment(int appointmentId, int dentistId) =>
        ChangeStatusByDentist(appointmentId, dentistId, AppointmentStatus.Confirmed, [AppointmentStatus.Pending], "Appointment approved.");

    public ServiceResult RejectAppointment(int appointmentId, int dentistId) =>
        ChangeStatusByDentist(appointmentId, dentistId, AppointmentStatus.Rejected, [AppointmentStatus.Pending], "Appointment rejected.");

    public ServiceResult CompleteAppointment(int appointmentId, int dentistId) =>
        ChangeStatusByDentist(appointmentId, dentistId, AppointmentStatus.Completed, [AppointmentStatus.Confirmed], "Appointment marked as completed.");

    private ServiceResult ChangeStatusByDentist(
        int appointmentId,
        int dentistId,
        AppointmentStatus target,
        AppointmentStatus[] allowedFrom,
        string successMessage)
    {
        var appt = store.Appointments.FirstOrDefault(a => a.Id == appointmentId);
        if (appt is null)
            return ServiceResult.Fail("Appointment not found.");

        var slot = store.Availabilities.FirstOrDefault(s => s.Id == appt.SlotId);
        if (slot is null || slot.DentistId != dentistId)
            return ServiceResult.Fail("You are not authorized to modify this appointment.");

        if (!allowedFrom.Contains(appt.Status))
            return ServiceResult.Fail($"Cannot change status from {appt.Status} to {target}.");

        appt.Status = target;
        return ServiceResult.Ok(successMessage);
    }
}
