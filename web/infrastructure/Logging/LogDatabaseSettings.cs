using Microsoft.Data.Sqlite;

namespace web.Infrastructure.Logging;

/// <summary>
/// Where log.db lives and how big it may grow. The path comes from <c>ConnectionStrings:Logs</c> (default <c>app_dbs/log.db</c>):
/// relative to the content root, or absolute, with environment variables such as <c>%LOCALAPPDATA%</c> expanded.
/// </summary>
public class LogDatabaseSettings
{
    public const string TableName = "Logs";

    /// <summary>The connection string used when <c>ConnectionStrings:Logs</c> is empty.</summary>
    public const string DefaultConnectionString = "Data Source=app_dbs/log.db";

    /// <summary>The ceiling for log.db. LogCleanupWorker deletes the oldest rows when the file is bigger.</summary>
    public const long MaxSizeBytes = 1L * 1024 * 1024 * 1024;

    /// <summary>The sink's own limit (PRAGMA max_page_count) in MB. Must be above MaxSizeBytes, or the sink stops writing before the clean-up runs.</summary>
    public const uint SinkMaxSizeMegabytes = 2048;

    public LogDatabaseSettings(string contentRootPath, string? connectionString = null)
    {
        var dataSource = new SqliteConnectionStringBuilder(
            string.IsNullOrWhiteSpace(connectionString) ? DefaultConnectionString : connectionString).DataSource;
        DatabasePath = Path.GetFullPath(Path.Combine(contentRootPath, Environment.ExpandEnvironmentVariables(dataSource)));
    }

    public string DatabasePath { get; }

    public string ReadOnlyConnectionString => new SqliteConnectionStringBuilder { DataSource = DatabasePath, Mode = SqliteOpenMode.ReadOnly }.ToString();

    public string ReadWriteConnectionString => new SqliteConnectionStringBuilder { DataSource = DatabasePath, Mode = SqliteOpenMode.ReadWrite }.ToString();
}
