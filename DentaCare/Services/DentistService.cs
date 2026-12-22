using DentaCare.Models;
using DentaCare.Repositories;
using DentaCare.Services.Interfaces;

namespace DentaCare.Services;

public class DentistService(DentistRepository dentists) : IDentistService
{
    public IReadOnlyList<DentistProfile> GetAllDentists()
    {
        return dentists.GetAll();
    }

    public DentistProfile? GetDentistProfile(int userId)
    {
        if (userId <= 0)
            return null;

        return dentists.GetById(userId);
    }
}
