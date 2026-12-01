using Microsoft.Data.Sqlite;

namespace HabitManager.Api;

public static class ConnectionStringResolver
{
    public static string Resolve(string connectionString, string contentRootPath)
    {
        var builder = new SqliteConnectionStringBuilder(connectionString);

        if (!Path.IsPathRooted(builder.DataSource))
            builder.DataSource = Path.Combine(contentRootPath, builder.DataSource);

        var directory = Path.GetDirectoryName(builder.DataSource);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        return builder.ToString();
    }
}
