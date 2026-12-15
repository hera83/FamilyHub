using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.Options;
using web.Infrastructure.LegacyData.Interfaces;

namespace web.Infrastructure.LegacyData;

/// <summary>
/// The DataProtection keys (they protect the Google tokens) from <c>keys/*.xml</c> in the old data folder. Must run first,
/// before anything uses DataProtection. Only keys that are missing are added, through DataProtection's own repository
/// (app.db), so an interrupted import carries on at the next start and keys already in app.db are kept.
/// </summary>
public class DataProtectionKeysImport(IOptions<KeyManagementOptions> keyManagementOptions) : ILegacyDataImport
{
    public string Source => "keys";

    public Task<LegacyImportResult?> ImportAsync(LegacyDataFolder folder, CancellationToken cancellationToken)
    {
        var directory = folder.GetPath(Source);
        var files = Directory.Exists(directory) ? Directory.GetFiles(directory, "*.xml") : [];
        if (files.Length == 0)
        {
            return Task.FromResult<LegacyImportResult?>(null);
        }

        // Read every file first, so an unreadable file stops the import before anything is written.
        // The file name is the friendly name the old repository gave the element (e.g. key-<id>).
        var oldElements = files
            .Order(StringComparer.Ordinal)
            .Select(file =>
            {
                using var stream = LegacyDataFolder.OpenRead(file);
                return (FriendlyName: Path.GetFileNameWithoutExtension(file), Element: XElement.Load(stream));
            })
            .ToList();

        var target = keyManagementOptions.Value.XmlRepository
            ?? throw new InvalidOperationException("DataProtection har ingen nøgle-database. Kald PersistKeysToDbContext i Program.cs.");
        var existing = target.GetAllElements().Select(Identity).ToHashSet(StringComparer.Ordinal);

        var added = 0;
        foreach (var (friendlyName, element) in oldElements)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (existing.Add(Identity(element)))
            {
                target.StoreElement(element, friendlyName);
                added++;
            }
        }

        return Task.FromResult<LegacyImportResult?>(
            LegacyImportResult.Imported($"Nøgler flyttet: {added} af {oldElements.Count}"));
    }

    // A key is identified by its id. Anything else (a revocation) by its whole content.
    private static string Identity(XElement element) =>
        element.Name.LocalName == "key" && element.Attribute("id")?.Value is { } id
            ? "key:" + id.ToLowerInvariant()
            : element.ToString(SaveOptions.DisableFormatting);
}
