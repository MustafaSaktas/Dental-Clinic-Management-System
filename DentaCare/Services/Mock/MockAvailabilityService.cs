using DentaCare.Models;
using DentaCare.Services.Interfaces;

namespace DentaCare.Services.Mock;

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
