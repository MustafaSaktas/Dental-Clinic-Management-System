using DentaCare.Helpers;
using DentaCare.Models;
using DentaCare.Repositories;
using DentaCare.Services.Interfaces;
using Microsoft.Data.Sqlite;

namespace DentaCare.Services;

public class AvailabilityService(AvailabilityRepository slots) : IAvailabilityService
{
    private const string AccessError = "You can only manage your own schedule.";
    private const string DatabaseError = "Unable to update the schedule. Please try again.";

    public IReadOnlyList<Availability> GetSlotsForDentist(int dentistId, DateTime? date = null)
    {
        try
        {
            return slots.GetSlots(dentistId, date);
        }
        catch (SqliteException ex)
        {
            System.Diagnostics.Trace.TraceError($"Schedule lookup failed. SQLite error {ex.SqliteErrorCode}.");
            return [];
        }
    }

    public IReadOnlyList<Availability> GetAvailableSlots(int dentistId, DateTime date)
    {
        var now = DateTime.Now;
        return GetSlotsForDentist(dentistId, date)
            .Where(slot => !slot.IsBooked && slot.SlotStart > now)
            .ToList();
    }

    public ServiceResult<Availability> AddSlot(int dentistId, DateTime slotStart, DateTime slotEnd)
    {
        if (!CanManage(dentistId))
            return ServiceResult<Availability>.Fail(AccessError);
        if (slotEnd <= slotStart)
            return ServiceResult<Availability>.Fail("End time must be after start time.");
        if (slotStart < DateTime.Now)
            return ServiceResult<Availability>.Fail("Cannot create a slot in the past.");

        try
        {
            int? id = slots.AddSlot(dentistId, slotStart, slotEnd);
            if (id is null)
                return ServiceResult<Availability>.Fail("The slot overlaps another slot or the dentist is unavailable.");

            var slot = new Availability
            {
                Id = id.Value,
                DentistId = dentistId,
                SlotStart = slotStart,
                SlotEnd = slotEnd
            };
            return ServiceResult<Availability>.Ok(slot, "Time slot added successfully.");
        }
        catch (SqliteException)
        {
            return ServiceResult<Availability>.Fail(DatabaseError);
        }
    }

    public ServiceResult DeleteSlot(int slotId, int dentistId)
    {
        if (!CanManage(dentistId))
            return ServiceResult.Fail(AccessError);

        try
        {
            return slots.DeleteSlot(slotId, dentistId)
                ? ServiceResult.Ok("Time slot deleted.")
                : ServiceResult.Fail("The slot is unavailable or has appointment history.");
        }
        catch (SqliteException)
        {
            return ServiceResult.Fail(DatabaseError);
        }
    }

    private static bool CanManage(int dentistId) =>
        SessionManager.CurrentUser is { Role: UserRole.Dentist, IsActive: true } user
        && user.Id == dentistId;
}
