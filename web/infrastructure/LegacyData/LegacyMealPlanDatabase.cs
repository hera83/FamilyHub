using System.Globalization;
using Microsoft.Data.Sqlite;

namespace web.Infrastructure.LegacyData;

/// <summary>
/// A copy of the old meal plan database (<c>madplan/madplan.db</c>, EF Core and SQLite) in a temporary folder. The old file and its
/// <c>-wal</c> file are only read and copied: SQLite opens the copy and folds the WAL into it, so the original is never changed or
/// locked. The copy is deleted on dispose. Rows are read by column name, so the oldest schema (dinners without courses) works too.
/// </summary>
public sealed class LegacyMealPlanDatabase : IAsyncDisposable
{
    public const string FileName = "madplan/madplan.db";

    private readonly string directory;
    private readonly SqliteConnection connection;

    private LegacyMealPlanDatabase(string directory, SqliteConnection connection)
    {
        this.directory = directory;
        this.connection = connection;
    }

    /// <summary>Copies the database at <paramref name="path"/> (and its <c>-wal</c> file, if any) and opens the copy.</summary>
    public static async Task<LegacyMealPlanDatabase> OpenAsync(string path, CancellationToken cancellationToken)
    {
        var directory = Path.Combine(Path.GetTempPath(), "familyhub-import-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var copy = Path.Combine(directory, "madplan.db");

            // The -shm file is not copied: it is only an index, which SQLite builds again from the -wal file.
            foreach (var suffix in new[] { "", "-wal" })
            {
                if (!File.Exists(path + suffix))
                {
                    continue;
                }

                await using var source = LegacyDataFolder.OpenRead(path + suffix);
                await using var target = new FileStream(copy + suffix, FileMode.CreateNew, FileAccess.Write);
                await source.CopyToAsync(target, cancellationToken);
            }

            // No pooling, so the file is closed on dispose and the folder can be deleted.
            var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = copy, Pooling = false }.ToString());
            await connection.OpenAsync(cancellationToken);
            return new LegacyMealPlanDatabase(directory, connection);
        }
        catch
        {
            DeleteFolder(directory);
            throw;
        }
    }

    /// <summary>Every row of <paramref name="table"/> by column name (case ignored). Empty if the table does not exist.</summary>
    public async Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> ReadAsync(string table, CancellationToken cancellationToken)
    {
        await using (var exists = connection.CreateCommand())
        {
            exists.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = @name";
            exists.Parameters.AddWithValue("@name", table);
            if (Convert.ToInt64(await exists.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) == 0)
            {
                return [];
            }
        }

        await using var query = connection.CreateCommand();
        query.CommandText = $"SELECT * FROM \"{table.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
        await using var reader = await query.ExecuteReaderAsync(cancellationToken);
        var rows = new List<IReadOnlyDictionary<string, object?>>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < reader.FieldCount; i++)
            {
                row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            }

            rows.Add(row);
        }

        return rows;
    }

    /// <summary>The column as text, or null if it is missing or empty.</summary>
    public static string? Text(IReadOnlyDictionary<string, object?> row, string column) =>
        row.GetValueOrDefault(column) is { } value ? Convert.ToString(value, CultureInfo.InvariantCulture) : null;

    /// <summary>The column as a whole number, or null if it is missing, empty or not a number.</summary>
    public static long? Integer(IReadOnlyDictionary<string, object?> row, string column) =>
        row.GetValueOrDefault(column) switch
        {
            long number => number,
            int number => number,
            double number when double.IsFinite(number) && Math.Floor(number) == number => (long)number,
            string text when long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) => number,
            _ => null,
        };

    /// <summary>The column as a decimal (EF Core stores it as invariant text), or null.</summary>
    public static decimal? Decimal(IReadOnlyDictionary<string, object?> row, string column) =>
        Text(row, column) is { } text && decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null;

    /// <summary>The column as a date (EF Core stores it as <c>yyyy-MM-dd</c>), or null.</summary>
    public static DateOnly? Date(IReadOnlyDictionary<string, object?> row, string column) =>
        Text(row, column) is { } text && DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

    /// <summary>The column as one of <typeparamref name="TEnum"/>'s values, or null if it is missing or not one of them.</summary>
    public static TEnum? EnumValue<TEnum>(IReadOnlyDictionary<string, object?> row, string column)
        where TEnum : struct, Enum =>
        Integer(row, column) is { } number and >= int.MinValue and <= int.MaxValue && Enum.IsDefined(typeof(TEnum), (int)number)
            ? (TEnum)Enum.ToObject(typeof(TEnum), (int)number)
            : null;

    public async ValueTask DisposeAsync()
    {
        await connection.DisposeAsync();
        DeleteFolder(directory);
    }

    private static void DeleteFolder(string folder)
    {
        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (IOException)
        {
            // Only a temporary copy. The system's temp folder is cleaned anyway.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
