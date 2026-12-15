namespace web.Services.Print.Interfaces;

public interface IPrintConfigurationProvider
{
    Task<PrintSettings> GetActiveConfigurationAsync(CancellationToken cancellationToken = default);
}
