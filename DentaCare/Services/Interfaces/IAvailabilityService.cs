using DentaCare.Models;

namespace DentaCare.Services.Interfaces;

public interface IAvailabilityService
{
    IReadOnlyList<Availability> GetSlotsForDentist(int dentistId, DateTime? date = null);
    IReadOnlyList<Availability> GetAvailableSlots(int dentistId, DateTime date);
    ServiceResult<Availability> AddSlot(int dentistId, DateTime slotStart, DateTime slotEnd);
    ServiceResult DeleteSlot(int slotId, int dentistId);
}
