using DentaCare.Data;
using DentaCare.Models;
using Microsoft.Data.Sqlite;

namespace DentaCare.Repositories;

public class DentistRepository
{
    private readonly Func<SqliteConnection> createConnection;

    public DentistRepository() : this(Database.CreateConnection) { }

    public DentistRepository(Func<SqliteConnection> createConnection)
    {
        this.createConnection = createConnection;
    }

    public IReadOnlyList<DentistProfile> GetAll() =>
        ReadProfiles().OrderBy(profile => profile.FullName).ToList();

    public DentistProfile? GetById(int userId) =>
        ReadProfiles(userId).FirstOrDefault();

    private IEnumerable<DentistProfile> ReadProfiles(int? userId = null)
    {
        using var connection = createConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT d.UserId, d.Specialty, d.Room, u.FullName, u.Email, u.Phone
            FROM DentistProfiles AS d
            INNER JOIN Users AS u ON u.Id = d.UserId
            WHERE u.Role = 'Dentist' AND u.IsActive = 1
            """;

        if (userId.HasValue)
        {
            command.CommandText += " AND d.UserId = $userId";
            command.Parameters.AddWithValue("$userId", userId.Value);
        }

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            yield return new DentistProfile
            {
                UserId = Convert.ToInt32(reader["UserId"]),
                Specialty = (string)reader["Specialty"],
                Room = (string)reader["Room"],
                FullName = (string)reader["FullName"],
                Email = (string)reader["Email"],
                Phone = (string)reader["Phone"]
            };
        }
    }
}
