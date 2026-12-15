namespace web.Services.Dexcom;

/// <summary>Which key a call sends in <c>x-api-key</c>. The app only has the family's key: the API's master key belongs to its administration.</summary>
public enum DexcomKey
{
    /// <summary>No key: <c>Health</c>.</summary>
    None,

    /// <summary><c>Dexcom:ApiKey</c>, the family's key: <c>Family</c> and <c>Follow</c>. The API refuses the master key here.</summary>
    Family,
}
