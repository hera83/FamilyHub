namespace web.Services.Dexcom.Interfaces;

public interface IDexcomConfigurationProvider
{
    Task<DexcomSettings> GetActiveConfigurationAsync(CancellationToken cancellationToken = default);
}
