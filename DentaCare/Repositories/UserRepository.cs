using DentaCare.Data;
using DentaCare.Helpers;
using DentaCare.Models;
using Microsoft.Data.Sqlite;

namespace DentaCare.Repositories;

public class UserRepository
{
    private readonly Func<SqliteConnection> createConnection;

    public UserRepository() : this(Database.CreateConnection) { }

    // Tests can supply connections to a separate database.
    public UserRepository(Func<SqliteConnection> createConnection)
    {
        this.createConnection = createConnection;
    }

    public User? GetById(int id)
    {
        return FindUser("SELECT * FROM Users WHERE Id = $value", id);
    }

    public User? GetByUsername(string username)
    {
        return FindUser("SELECT * FROM Users WHERE Username = $value", username.Trim());
    }

    private User? FindUser(string sql, object value)
    {
        using var connection = createConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$value", value);

        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return null;

        return new User
        {
            Id = Convert.ToInt32(reader["Id"]),
            Username = (string)reader["Username"],
            PasswordHash = (string)reader["PasswordHash"],
            FullName = (string)reader["FullName"],
            Email = (string)reader["Email"],
            Phone = (string)reader["Phone"],
            Role = Enum.Parse<UserRole>((string)reader["Role"]),
            IsActive = Convert.ToBoolean(reader["IsActive"])
        };
    }

    public bool IsUsernameAvailable(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return false;

        using var connection = createConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1 FROM Users WHERE Username = $username";
        command.Parameters.AddWithValue("$username", username.Trim());
        return command.ExecuteScalar() is null;
    }

    public int Add(User user, string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(user.Username);
        string hash = PasswordHelper.HashPassword(password);

        using var connection = createConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Users (Username, PasswordHash, FullName, Email, Phone, Role, IsActive)
            VALUES ($username, $hash, $name, $email, $phone, $role, $active)
            RETURNING Id
            """;
        command.Parameters.AddWithValue("$username", user.Username.Trim());
        command.Parameters.AddWithValue("$hash", hash);
        command.Parameters.AddWithValue("$name", user.FullName.Trim());
        command.Parameters.AddWithValue("$email", user.Email.Trim());
        command.Parameters.AddWithValue("$phone", user.Phone.Trim());
        command.Parameters.AddWithValue("$role", user.Role.ToString());
        command.Parameters.AddWithValue("$active", user.IsActive);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public bool UpdateProfile(int userId, string fullName, string email, string phone)
    {
        using var connection = createConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Users SET FullName = $name, Email = $email, Phone = $phone
            WHERE Id = $id AND IsActive = 1
            """;
        command.Parameters.AddWithValue("$id", userId);
        command.Parameters.AddWithValue("$name", fullName.Trim());
        command.Parameters.AddWithValue("$email", email.Trim());
        command.Parameters.AddWithValue("$phone", phone.Trim());
        return command.ExecuteNonQuery() == 1;
    }

    public bool UpdatePassword(int userId, string currentHash, string newPassword)
    {
        string newHash = PasswordHelper.HashPassword(newPassword);
        using var connection = createConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        // Do not overwrite a password changed since verification.
        command.CommandText = """
            UPDATE Users SET PasswordHash = $newHash
            WHERE Id = $id AND IsActive = 1 AND PasswordHash = $currentHash
            """;
        command.Parameters.AddWithValue("$id", userId);
        command.Parameters.AddWithValue("$currentHash", currentHash);
        command.Parameters.AddWithValue("$newHash", newHash);
        return command.ExecuteNonQuery() == 1;
    }

    public bool Delete(int userId)
    {
        using var connection = createConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        // Block both cascade paths before they can remove clinical records.
        command.CommandText = """
            DELETE FROM Users
            WHERE Id = $id
              AND NOT EXISTS (SELECT 1 FROM Appointments WHERE PatientId = $id)
              AND NOT EXISTS (SELECT 1 FROM DentistProfiles WHERE UserId = $id)
            """;
        command.Parameters.AddWithValue("$id", userId);
        return command.ExecuteNonQuery() == 1;
    }
}
