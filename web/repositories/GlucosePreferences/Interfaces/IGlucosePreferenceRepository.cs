using web.Repositories.GlucosePreferences.Dtos;

namespace web.Repositories.GlucosePreferences.Interfaces;

public interface IGlucosePreferenceRepository
{
    /// <summary>The settings, or null when none have been saved yet.</summary>
    Task<GlucosePreferenceDto?> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Replaces the settings (the one row is created the first time).</summary>
    Task SaveAsync(GlucosePreferenceDto preference, CancellationToken cancellationToken = default);

    Task<bool> AnyAsync(CancellationToken cancellationToken = default);
}
