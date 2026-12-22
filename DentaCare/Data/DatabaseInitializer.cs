using Microsoft.Data.Sqlite;

namespace DentaCare.Data;

internal static class DatabaseInitializer
{
    public static void Initialize() => Initialize(Database.CreateConnection);

    internal static void Initialize(Func<SqliteConnection> createConnection)
    {
        string schemaPath = Path.Combine(AppContext.BaseDirectory, "Resources", "Database", "schema.sql");
        string schema = File.ReadAllText(schemaPath);

        using var connection = createConnection();
        connection.Open();

        // Apply the entire schema or roll back if any statement fails.
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = schema;
        command.ExecuteNonQuery();
        transaction.Commit();
    }
}
