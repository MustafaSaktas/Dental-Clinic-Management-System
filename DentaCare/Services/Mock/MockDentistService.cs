using DentaCare.Models;
using DentaCare.Services.Interfaces;

namespace DentaCare.Services.Mock;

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
