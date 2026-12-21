using DentaCare.Helpers;
using DentaCare.Models;
using DentaCare.Services.Interfaces;

namespace DentaCare.Services.Mock;

public class MockAuthService(MockDataStore store) : IAuthService
{
    public ServiceResult<User> Login(string username, string password)
    {
        var user = store.Users.FirstOrDefault(u =>
            u.IsActive && string.Equals(u.Username, username.Trim(), StringComparison.OrdinalIgnoreCase));

        if (user is null || user.PasswordHash != $"mock:{password}")
            return ServiceResult<User>.Fail("Invalid username or password.");

        SessionManager.SetCurrentUser(user);
        return ServiceResult<User>.Ok(user, "Login successful.");
    }

    public ServiceResult<User> RegisterPatient(string username, string password, string fullName, string email, string phone)
    {
        username = username.Trim();
        if (store.Users.Any(u => string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase)))
            return ServiceResult<User>.Fail("This username is already taken.");

        var user = new User
        {
            Id = store.NextUserId(),
            Username = username,
            PasswordHash = $"mock:{password}",
            FullName = fullName.Trim(),
            Email = email.Trim(),
            Phone = phone.Trim(),
            Role = UserRole.Patient, // Self-registration is always Patient
            IsActive = true
        };

        store.Users.Add(user);
        return ServiceResult<User>.Ok(user, "Account created successfully. You can now sign in.");
    }

    public ServiceResult<User> UpdateProfile(int userId, string fullName, string email, string phone)
    {
        var user = store.Users.FirstOrDefault(u => u.Id == userId);
        if (user is null)
            return ServiceResult<User>.Fail("User not found.");

        user.FullName = fullName.Trim();
        user.Email = email.Trim();
        user.Phone = phone.Trim();

        if (SessionManager.CurrentUser?.Id == user.Id)
            SessionManager.SetCurrentUser(user);

        return ServiceResult<User>.Ok(user, "Profile updated successfully.");
    }

    public ServiceResult ChangePassword(int userId, string currentPassword, string newPassword)
    {
        var user = store.Users.FirstOrDefault(u => u.Id == userId);
        if (user is null)
            return ServiceResult.Fail("User not found.");

        if (user.PasswordHash != $"mock:{currentPassword}")
            return ServiceResult.Fail("Current password is incorrect.");

        user.PasswordHash = $"mock:{newPassword}";
        return ServiceResult.Ok("Password updated successfully.");
    }

    public void Logout() => SessionManager.Clear();
}

public class MockDentistService(MockDataStore store) : IDentistService
{
    public IReadOnlyList<DentistProfile> GetAllDentists() =>
        store.DentistProfiles
            .Select(p =>
            {
                var u = store.Users.FirstOrDefault(x => x.Id == p.UserId);
                return new DentistProfile
                {
                    UserId = p.UserId,
                    Specialty = p.Specialty,
                    Room = p.Room,
                    FullName = u?.FullName ?? "Unknown",
                    Email = u?.Email ?? "",
                    Phone = u?.Phone ?? ""
                };
            })
            .OrderBy(p => p.FullName)
            .ToList();

    public DentistProfile? GetDentistProfile(int userId) =>
        GetAllDentists().FirstOrDefault(d => d.UserId == userId);
}

public class MockAvailabilityService(MockDataStore store) : IAvailabilityService
{
    public IReadOnlyList<Availability> GetSlotsForDentist(int dentistId, DateTime? date = null)
    {
        var dentistName = store.Users.FirstOrDefault(u => u.Id == dentistId)?.FullName ?? "";
        var query = store.Availabilities.Where(s => s.DentistId == dentistId);
        if (date.HasValue)
            query = query.Where(s => s.SlotStart.Date == date.Value.Date);

        return query
            .OrderBy(s => s.SlotStart)
            .Select(s => new Availability
            {
                Id = s.Id,
                DentistId = s.DentistId,
                SlotStart = s.SlotStart,
                SlotEnd = s.SlotEnd,
                DentistName = dentistName,
                IsBooked = store.IsSlotActivelyBooked(s.Id)
            })
            .ToList();
    }

    public IReadOnlyList<Availability> GetAvailableSlots(int dentistId, DateTime date) =>
        GetSlotsForDentist(dentistId, date)
            .Where(s => !s.IsBooked && s.SlotStart > DateTime.Now)
            .ToList();

    public ServiceResult<Availability> AddSlot(int dentistId, DateTime slotStart, DateTime slotEnd)
    {
        if (slotEnd <= slotStart)
            return ServiceResult<Availability>.Fail("End time must be after start time.");

        if (slotStart < DateTime.Now)
            return ServiceResult<Availability>.Fail("Cannot create a slot in the past.");

        bool overlaps = store.Availabilities.Any(s =>
            s.DentistId == dentistId && slotStart < s.SlotEnd && slotEnd > s.SlotStart);
        if (overlaps)
            return ServiceResult<Availability>.Fail("This time slot overlaps with an existing slot.");

        var slot = new Availability
        {
            Id = store.NextSlotId(),
            DentistId = dentistId,
            SlotStart = slotStart,
            SlotEnd = slotEnd
        };
        store.Availabilities.Add(slot);
        return ServiceResult<Availability>.Ok(slot, "Time slot added successfully.");
    }

    public ServiceResult DeleteSlot(int slotId, int dentistId)
    {
        var slot = store.Availabilities.FirstOrDefault(s => s.Id == slotId && s.DentistId == dentistId);
        if (slot is null)
            return ServiceResult.Fail("Time slot not found.");

        if (store.IsSlotActivelyBooked(slotId))
            return ServiceResult.Fail("Cannot delete a slot that has an active or completed appointment.");

        store.Availabilities.Remove(slot);
        return ServiceResult.Ok("Time slot deleted.");
    }
}

public class MockAppointmentService(MockDataStore store) : IAppointmentService
{
    public IReadOnlyList<Appointment> GetPatientAppointments(int patientId, AppointmentStatus? statusFilter = null)
    {
        var list = store.Appointments
            .Where(a => a.PatientId == patientId)
            .Where(a => !statusFilter.HasValue || a.Status == statusFilter.Value)
            .Select(store.HydrateAppointment)
            .OrderByDescending(a => a.SlotStart)
            .ToList();
        return list;
    }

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

        var overviews = patientIds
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

        return overviews;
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

public class MockReportService(IAppointmentService appointments, ITreatmentService treatments) : IReportService
{
    public PatientDashboardSummary GetPatientDashboardSummary(int patientId)
    {
        var appts = appointments.GetPatientAppointments(patientId);
        var upcoming = appts
            .Where(a => a.SlotStart >= DateTime.Now && a.Status is AppointmentStatus.Pending or AppointmentStatus.Confirmed)
            .OrderBy(a => a.SlotStart)
            .ToList();

        return new PatientDashboardSummary(
            UpcomingCount: upcoming.Count,
            PendingCount: appts.Count(a => a.Status == AppointmentStatus.Pending),
            CompletedCount: appts.Count(a => a.Status == AppointmentStatus.Completed),
            TotalTreatments: treatments.GetPatientTreatments(patientId).Count,
            NextAppointment: upcoming.FirstOrDefault()
        );
    }

    public DentistDashboardSummary GetDentistDashboardSummary(int dentistId)
    {
        var appts = appointments.GetDentistAppointments(dentistId);
        var today = DateTime.Today;
        return new DentistDashboardSummary(
            TodayAppointments: appts.Count(a => a.SlotStart.Date == today),
            TotalPatients: appts.Select(a => a.PatientId).Distinct().Count(),
            PendingRequests: appts.Count(a => a.Status == AppointmentStatus.Pending),
            CompletedToday: appts.Count(a => a.SlotStart.Date == today && a.Status == AppointmentStatus.Completed)
        );
    }

    public IReadOnlyList<ChartDataPoint> GetWeeklyAppointmentStats(int dentistId)
    {
        var appts = appointments.GetDentistAppointments(dentistId);
        var startDay = DateTime.Today.AddDays(-6);
        var result = new List<ChartDataPoint>();
        for (int i = 0; i < 7; i++)
        {
            var day = startDay.AddDays(i);
            int count = appts.Count(a => a.SlotStart.Date == day);
            result.Add(new ChartDataPoint(day.ToString("ddd"), count));
        }
        return result;
    }

    public IReadOnlyList<ChartDataPoint> GetStatusBreakdown(int dentistId)
    {
        var appts = appointments.GetDentistAppointments(dentistId);
        return Enum.GetValues<AppointmentStatus>()
            .Select(status => new ChartDataPoint(status.ToString(), appts.Count(a => a.Status == status)))
            .ToList();
    }

    public IReadOnlyList<ChartDataPoint> GetTreatmentBreakdown(int dentistId)
    {
        return treatments.GetDentistTreatments(dentistId)
            .GroupBy(t => t.ProcedureName)
            .OrderByDescending(g => g.Count())
            .Select(g => new ChartDataPoint(g.Key, g.Count()))
            .ToList();
    }
}
