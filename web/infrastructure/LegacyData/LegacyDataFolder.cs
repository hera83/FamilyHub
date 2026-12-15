namespace web.Infrastructure.LegacyData;

/// <summary>
/// The data folder from before app.db (<c>LegacyImport:DataDirectory</c>). Only read: nothing here creates, changes, moves
/// or deletes anything in it, so it can be mounted read-only.
/// </summary>
public class LegacyDataFolder
{
    public const string ConfigurationKey = "LegacyImport:DataDirectory";

    public LegacyDataFolder(IConfiguration configuration)
    {
        // Empty = where the old app kept its data: FamilyHub:DataDirectory, else %LOCALAPPDATA%\FamilyHub (as AppDataPaths).
        var configured = configuration[ConfigurationKey];
        if (string.IsNullOrWhiteSpace(configured))
        {
            configured = configuration["FamilyHub:DataDirectory"];
        }

        Root = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), "FamilyHub")
            : Path.GetFullPath(Environment.ExpandEnvironmentVariables(configured));
    }

    /// <summary>The old data folder. May not exist, e.g. on a new installation.</summary>
    public string Root { get; }

    /// <summary>Full path to an old file or folder. Never creates anything.</summary>
    public string GetPath(string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        var full = Path.GetFullPath(Path.Combine(Root, relativePath));
        var rootWithSeparator = Path.TrimEndingDirectorySeparator(Root) + Path.DirectorySeparatorChar;
        if (!full.StartsWith(rootWithSeparator, StringComparison.Ordinal))
        {
            throw new ArgumentException($"Stien '{relativePath}' peger uden for den gamle datamappe.", nameof(relativePath));
        }

        return full;
    }

    /// <summary>Opens an old file for reading only, so the file is never locked against the old app or changed.</summary>
    public static FileStream OpenRead(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
}
