using System.Text.Json;
using web.Infrastructure.LegacyData.Interfaces;
using web.Infrastructure.Storage;
using web.Repositories.GoogleAccounts.Dtos;
using web.Repositories.GoogleAccounts.Interfaces;
using web.Services.Google.Interfaces;

namespace web.Infrastructure.LegacyData;

/// <summary>
/// The connected Google accounts from <c>kalender/google-konti.json</c>. The refresh tokens are moved exactly as they are: they are
/// encrypted with the DataProtection keys, which the keys import has already moved, so they can still be read.
/// </summary>
public class GoogleAccountsImport(
    IGoogleAccountRepository accountRepository,
    IGoogleConfigurationProvider googleConfiguration,
    ILogger<GoogleAccountsImport> logger) : ILegacyDataImport
{
    /// <summary>The old app could also read the OAuth client from this file in the data folder. It is no longer used.</summary>
    public const string OldKeyFile = "kalender/google-client.json";

    public string Source => "kalender/google-konti.json";

    public async Task<LegacyImportResult?> ImportAsync(LegacyDataFolder folder, CancellationToken cancellationToken)
    {
        await WarnAboutOldKeyFileAsync(folder, cancellationToken);

        var path = folder.GetPath(Source);
        if (!File.Exists(path))
        {
            return null;
        }

        if (await accountRepository.AnyAsync(cancellationToken))
        {
            return LegacyImportResult.Skipped("Google-konti fandtes allerede");
        }

        OldAccountsFile old;
        await using (var stream = LegacyDataFolder.OpenRead(path))
        {
            old = await JsonSerializer.DeserializeAsync<OldAccountsFile>(stream, HubJson.Files, cancellationToken) ?? new OldAccountsFile();
        }

        // An account without an id or a token could never be used. The old app skipped such entries too.
        var accounts = (old.Accounts ?? [])
            .OfType<OldAccount>()
            .Where(a => !string.IsNullOrWhiteSpace(a.Id) && !string.IsNullOrWhiteSpace(a.ProtectedRefreshToken))
            .DistinctBy(a => a.Id, StringComparer.Ordinal)
            .Select(a => new GoogleAccountDto
            {
                GoogleUserId = a.Id!,
                Email = a.Email ?? a.Id!,
                ProtectedRefreshToken = a.ProtectedRefreshToken!,
                ConnectedAt = a.ConnectedAt?.UtcDateTime ?? DateTime.UtcNow,
                NeedsReconnect = a.NeedsReconnect
            })
            .ToList();

        await accountRepository.SaveAllAsync(accounts, cancellationToken);
        return LegacyImportResult.Imported($"Konti: {accounts.Count}");
    }

    // The server reads the client from Google:ClientId and Google:ClientSecret. Only the key names are logged, never the file's content.
    private async Task WarnAboutOldKeyFileAsync(LegacyDataFolder folder, CancellationToken cancellationToken)
    {
        if (File.Exists(folder.GetPath(OldKeyFile)) && !(await googleConfiguration.GetActiveConfigurationAsync(cancellationToken)).IsConfigured)
        {
            logger.LogWarning("The old Google key file {OldKeyFile} in the old data folder is no longer used. Set Google:ClientId and Google:ClientSecret, or Google:KeyFile",
                OldKeyFile);
        }
    }

    private sealed class OldAccountsFile
    {
        public List<OldAccount?>? Accounts { get; set; }
    }

    private sealed class OldAccount
    {
        public string? Id { get; set; }

        public string? Email { get; set; }

        public string? ProtectedRefreshToken { get; set; }

        public DateTimeOffset? ConnectedAt { get; set; }

        public bool NeedsReconnect { get; set; }
    }
}
