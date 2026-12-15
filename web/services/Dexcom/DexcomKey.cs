namespace web.Services.Dexcom;

/// <summary>Which key a call sends in <c>x-api-key</c>. The API never accepts one in place of the other.</summary>
public enum DexcomKey
{
    /// <summary>No key: <c>Health</c>.</summary>
    None,

    /// <summary><c>Dexcom:ApiKey</c>, the family's key: <c>Family</c> and <c>Follow</c>. The API refuses the master key here.</summary>
    Family,

    /// <summary><c>Dexcom:MasterKey</c>: <c>Keys</c> and <c>Logs</c>.</summary>
    Master,
}
