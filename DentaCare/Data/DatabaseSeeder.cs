using DentaCare.Helpers;
using Microsoft.Data.Sqlite;

namespace DentaCare.Data;

internal class DatabaseSeeder(Func<SqliteConnection> createConnection)
{
    internal record Dentist(string FullName, string Username, string Specialty);
    internal sealed class SetupException(string message) : Exception(message);

    private static readonly Dentist[] InitialDentists =
    [
        new("Kaan Kuyucak", "kaankuyucak", "General Dentistry"),
        new("Ayşe Nur Atmaca", "aysenuratmaca", "Orthodontics")
    ];

    public IReadOnlyList<Dentist> GetMissingDentists() => RunSetup(null);

    public void CompleteSetup(IReadOnlyDictionary<string, string> passwords)
    {
        ArgumentNullException.ThrowIfNull(passwords);
        RunSetup(passwords);
    }

    private List<Dentist> RunSetup(IReadOnlyDictionary<string, string>? passwords)
    {
        using var connection = createConnection();
        connection.Open();
        // Recheck under a write lock, including when two setup windows are open.
        using var transaction = connection.BeginTransaction(deferred: false);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;

        // Version 1 closes setup permanently, even if a dentist is later deleted.
        command.CommandText = "PRAGMA user_version";
        if (Convert.ToInt32(command.ExecuteScalar()) != 0)
            return [];

        var missing = new List<Dentist>();
        foreach (var dentist in InitialDentists)
        {
            command.Parameters.Clear();
            command.CommandText = """
                SELECT u.Id, u.Role, d.UserId
                FROM Users u LEFT JOIN DentistProfiles d ON d.UserId = u.Id
                WHERE u.Username = $username
                """;
            command.Parameters.AddWithValue("$username", dentist.Username);
            long? userId = null;
            using (var reader = command.ExecuteReader())
            {
                if (reader.Read())
                {
                    if (reader.GetString(1) != "Dentist")
                        throw new SetupException(
                            Language.Format("The username '{0}' belongs to a different role. Contact the clinic administrator.", dentist.Username));
                    if (!reader.IsDBNull(2))
                        continue;

                    userId = reader.GetInt64(0);
                }
            }

            if (userId is null)
            {
                missing.Add(dentist);
                if (passwords is null)
                    continue;
                if (!passwords.TryGetValue(dentist.Username, out var password) ||
                    string.IsNullOrWhiteSpace(password) || password.Length < 8)
                    throw new SetupException(Language.Format("Enter at least 8 characters for {0}.", dentist.Username));

                userId = InsertDentist(command, dentist, password);
            }

            // Only add missing profiles. Never change existing credentials or status.
            command.Parameters.Clear();
            command.CommandText = """
                INSERT INTO DentistProfiles (UserId, Specialty, Room)
                VALUES ($id, $specialty, '')
                """;
            command.Parameters.AddWithValue("$id", userId.Value);
            command.Parameters.AddWithValue("$specialty", dentist.Specialty);
            command.ExecuteNonQuery();
        }

        // A preview with missing accounts must not commit any partial profile repairs.
        if (passwords is null && missing.Count > 0)
            return missing;

        command.CommandText = "PRAGMA user_version = 1";
        command.ExecuteNonQuery();
        transaction.Commit();
        return [];
    }

    private static long InsertDentist(SqliteCommand command, Dentist dentist, string password)
    {
        command.Parameters.Clear();
        command.CommandText = """
            INSERT INTO Users (Username, PasswordHash, FullName, Email, Role, IsActive)
            VALUES ($username, $hash, $name, $email, 'Dentist', 1)
            RETURNING Id
            """;
        command.Parameters.AddWithValue("$username", dentist.Username);
        command.Parameters.AddWithValue("$hash", PasswordHelper.HashPassword(password));
        command.Parameters.AddWithValue("$name", dentist.FullName);
        command.Parameters.AddWithValue("$email", dentist.Username + "@example.com");
        return Convert.ToInt64(command.ExecuteScalar());
    }
}
