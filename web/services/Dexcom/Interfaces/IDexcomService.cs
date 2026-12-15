using web.Services.Dexcom.Dtos.Dexcom;
using web.Services.Dexcom.Dtos.Health;

namespace web.Services.Dexcom.Interfaces;

/// <summary>Glucose readings from the family's own API in front of Dexcom. Read only. Throws <see cref="DexcomException"/>.</summary>
public interface IDexcomService
{
    /// <summary>The key and the address are set (<c>Dexcom:ApiKey</c>, <c>Dexcom:BaseUrl</c>).</summary>
    Task<bool> IsConfiguredAsync(CancellationToken cancellationToken = default);

    /// <summary><c>GET /Dexcom/Latest</c>: the newest reading, always with time and value. It may be old if the sensor is out of range.</summary>
    Task<GlucoseReadingResponseDto> GetLatestAsync(CancellationToken cancellationToken = default);

    /// <summary><c>GET /Dexcom/Readings</c>: every reading in the period. A period that ends before it begins is not sent.</summary>
    Task<GlucoseReadingSearchResponseDto> GetReadingsAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken = default);

    /// <summary><c>GET /Health</c>: whether the API is up and still receives readings. A 503 is a normal answer here.</summary>
    Task<HealthResponseDto> GetHealthAsync(CancellationToken cancellationToken = default);
}
