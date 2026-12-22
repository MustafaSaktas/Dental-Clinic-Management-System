using System.Globalization;
using DentaCare.Data;
using DentaCare.Models;
using Microsoft.Data.Sqlite;

namespace DentaCare.Repositories;

public class AvailabilityRepository
{
    private readonly Func<SqliteConnection> createConnection;

    public AvailabilityRepository() : this(Database.CreateConnection) { }

    public AvailabilityRepository(Func<SqliteConnection> createConnection)
    {
        this.createConnection = createConnection;
    }

    public IReadOnlyList<Availability> GetSlots(int dentistId, DateTime? date = null)
    {
        using var connection = createConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT s.Id, s.SlotStart, s.SlotEnd, u.FullName,
                   EXISTS (SELECT 1 FROM Appointments a WHERE a.SlotId = s.Id
                           AND a.Status IN ('Pending', 'Confirmed', 'Completed')) AS IsBooked
            FROM Availability s
            JOIN DentistProfiles d ON d.UserId = s.DentistId
            JOIN Users u ON u.Id = d.UserId
            WHERE s.DentistId = $dentist AND u.Role = 'Dentist' AND u.IsActive = 1
              AND ($date IS NULL OR substr(s.SlotStart, 1, 10) = $date)
            ORDER BY replace(s.SlotStart, ' ', 'T')
            """;
        command.Parameters.AddWithValue("$dentist", dentistId);
        command.Parameters.AddWithValue("$date", date.HasValue
            ? date.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : DBNull.Value);

        var slots = new List<Availability>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            slots.Add(new Availability
            {
                Id = reader.GetInt32(0),
                DentistId = dentistId,
                SlotStart = reader.GetDateTime(1),
                SlotEnd = reader.GetDateTime(2),
                DentistName = reader.GetString(3),
                IsBooked = reader.GetBoolean(4)
            });
        }
        return slots;
    }

    public int? AddSlot(int dentistId, DateTime start, DateTime end)
    {
        if (start <= DateTime.Now || end <= start)
            return null;

        using var connection = createConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        // Check and insert in one statement so concurrent requests cannot overlap.
        command.CommandText = """
            INSERT INTO Availability (DentistId, SlotStart, SlotEnd)
            SELECT d.UserId, $start, $end
            FROM DentistProfiles d JOIN Users u ON u.Id = d.UserId
            WHERE d.UserId = $dentist AND u.Role = 'Dentist' AND u.IsActive = 1
              AND NOT EXISTS (
                  SELECT 1 FROM Availability
                  WHERE DentistId = $dentist
                    AND replace(SlotStart, ' ', 'T') < $end
                    AND replace(SlotEnd, ' ', 'T') > $start
              )
            RETURNING Id
            """;
        command.Parameters.AddWithValue("$dentist", dentistId);
        command.Parameters.AddWithValue("$start", start.ToString("yyyy-MM-ddTHH:mm:ss.FFFFFFF", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$end", end.ToString("yyyy-MM-ddTHH:mm:ss.FFFFFFF", CultureInfo.InvariantCulture));
        var id = command.ExecuteScalar();
        return id is null ? null : Convert.ToInt32(id);
    }

    public bool DeleteSlot(int slotId, int dentistId)
    {
        using var connection = createConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        // Preserve all appointment history, including cancelled and rejected bookings.
        command.CommandText = """
            DELETE FROM Availability
            WHERE Id = $slot AND DentistId = $dentist
              AND EXISTS (SELECT 1 FROM Users WHERE Id = $dentist AND Role = 'Dentist' AND IsActive = 1)
              AND NOT EXISTS (SELECT 1 FROM Appointments WHERE SlotId = $slot)
            """;
        command.Parameters.AddWithValue("$slot", slotId);
        command.Parameters.AddWithValue("$dentist", dentistId);
        return command.ExecuteNonQuery() == 1;
    }
}
