using Microsoft.Data.Sqlite;

namespace DentaCare.Data;

internal static class Database
{
    public static SqliteConnection CreateConnection()
    {
        string localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrEmpty(localData))
            throw new IOException("The local application data folder is unavailable.");

        string directory = Path.Combine(localData, "DentaCare");
        Directory.CreateDirectory(directory);

        var settings = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(directory, "dentacare.db"),
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true
        };

        return new SqliteConnection(settings.ConnectionString);
    }
}
