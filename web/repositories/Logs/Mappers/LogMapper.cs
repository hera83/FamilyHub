using System.Globalization;
using Microsoft.Data.Sqlite;
using web.Repositories.Logs.Dtos;

namespace web.Repositories.Logs.Mappers;

public static class LogMapper
{
    /// <summary>The columns in the sink's table, in the order ToDto reads them.</summary>
    public const string Columns = "id, Timestamp, Level, RenderedMessage, Exception, Properties";

    /// <summary>
    /// Timestamp as SQL in the invariant format yyyy-MM-ddTHH:mm:ss.fff. The sink formats it with the current culture,
    /// and the app runs in Danish, where the time separator is a full stop (2026-12-15T12.46.46.325).
    /// </summary>
    public const string NormalizedTimestampSql = "(substr(Timestamp, 1, 13) || ':' || substr(Timestamp, 15, 2) || ':' || substr(Timestamp, 18))";

    public static LogDto ToDto(this SqliteDataReader reader) => new()
    {
        Id = reader.GetInt64(0),
        TimestampUtc = DateTime.SpecifyKind(DateTime.Parse(NormalizeTimestamp(reader.GetString(1)), CultureInfo.InvariantCulture), DateTimeKind.Utc),
        Level = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
        Message = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
        Exception = reader.IsDBNull(4) || reader.GetString(4).Length == 0 ? null : reader.GetString(4),
        Properties = reader.IsDBNull(5) ? null : reader.GetString(5)
    };

    /// <summary>The same as NormalizedTimestampSql: the two time separators become colons, whatever the culture wrote.</summary>
    public static string NormalizeTimestamp(string timestamp) =>
        timestamp.Length < 17 ? timestamp : $"{timestamp[..13]}:{timestamp[14..16]}:{timestamp[17..]}";
}
