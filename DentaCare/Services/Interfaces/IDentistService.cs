using DentaCare.Models;

namespace DentaCare.Services.Interfaces;

public interface IDentistService
{
    IReadOnlyList<DentistProfile> GetAllDentists();
    DentistProfile? GetDentistProfile(int userId);
}
