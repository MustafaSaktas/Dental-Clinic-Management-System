using DentaCare.Models;
using DentaCare.Repositories;
using DentaCare.Services.Interfaces;
using Microsoft.Data.Sqlite;

namespace DentaCare.Services;

public class DentistService(DentistRepository dentists) : IDentistService
{
    public IReadOnlyList<DentistProfile> GetAllDentists()
    {
        try
        {
            return dentists.GetAll();
        }
        catch (SqliteException ex)
        {
            System.Diagnostics.Trace.TraceError($"Dentist list failed. SQLite error {ex.SqliteErrorCode}.");
            return [];
        }
    }

    public DentistProfile? GetDentistProfile(int userId)
    {
        if (userId <= 0)
            return null;

        try
        {
            return dentists.GetById(userId);
        }
        catch (SqliteException ex)
        {
            System.Diagnostics.Trace.TraceError($"Dentist lookup failed. SQLite error {ex.SqliteErrorCode}.");
            return null;
        }
    }
}
