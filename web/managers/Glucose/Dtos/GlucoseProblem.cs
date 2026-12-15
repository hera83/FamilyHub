namespace web.Managers.Glucose.Dtos;

/// <summary>Why the readings could not be fetched: shown with an InfoBox, never with toasts.</summary>
public enum GlucoseProblem
{
    None,

    /// <summary>No address or key (Dexcom:BaseUrl, Dexcom:ApiKey).</summary>
    NotConfigured,

    /// <summary>The API could not be reached.</summary>
    Offline,

    /// <summary>The API rejected the key.</summary>
    Unauthorized,

    /// <summary>Anything else; details are in the log.</summary>
    Failed,
}
