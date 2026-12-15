namespace web.Infrastructure.Storage;

/// <summary>
/// Where app.db lies (<c>ConnectionStrings:Default</c>, made absolute in Program.cs), so Indstillinger can show the folder
/// that holds the family's data and must be backed up.
/// </summary>
public class AppDatabaseSettings(string databasePath)
{
    /// <summary>Full path to app.db.</summary>
    public string DatabasePath { get; } = databasePath;

    /// <summary>The folder with app.db and log.db (<c>app_dbs/</c>).</summary>
    public string Folder => Path.GetDirectoryName(DatabasePath) ?? DatabasePath;
}
