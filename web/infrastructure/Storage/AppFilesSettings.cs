namespace web.Infrastructure.Storage;

/// <summary>
/// Where the app keeps its files (files.md): <c>AppFiles:Path</c>, default <c>app_files</c> relative to the app's folder, with
/// environment variables expanded like the databases (the project's deviation 13), so the demo and the tests never touch the real files.
/// </summary>
public class AppFilesSettings
{
    public const string ConfigurationKey = "AppFiles:Path";
    public const string DefaultPath = "app_files";

    public AppFilesSettings(string folder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        Folder = Path.GetFullPath(folder);
    }

    /// <summary>The full path to <c>app_files/</c>.</summary>
    public string Folder { get; }

    /// <summary>The folder from configuration, relative to <paramref name="contentRootPath"/> unless it is absolute.</summary>
    public static AppFilesSettings From(IConfiguration configuration, string contentRootPath)
    {
        var configured = configuration[ConfigurationKey];
        var path = string.IsNullOrWhiteSpace(configured) ? DefaultPath : Environment.ExpandEnvironmentVariables(configured.Trim());
        return new AppFilesSettings(Path.Combine(contentRootPath, path));
    }

    /// <summary>
    /// The full path of a file under <c>app_files/</c>, or null when <paramref name="relativePath"/> is absolute or leads outside the
    /// folder. A path from the database is still checked, so a changed row can never point at another file on the server.
    /// </summary>
    public string? FullPath(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath) || Path.IsPathRooted(relativePath))
        {
            return null;
        }

        var full = Path.GetFullPath(Path.Combine(Folder, relativePath));
        var root = Path.EndsInDirectorySeparator(Folder) ? Folder : Folder + Path.DirectorySeparatorChar;
        return full.StartsWith(root, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal) ? full : null;
    }
}
