namespace web.Services.Dexcom;

/// <summary>What kind of problem a <see cref="DexcomException"/> is. The glucose manager decides what to show from it.</summary>
public enum DexcomProblem
{
    /// <summary>Dexcom:ApiKey is empty, or Dexcom:BaseUrl is not an http(s) address.</summary>
    NotConfigured,

    /// <summary>The API could not be reached or did not answer in time.</summary>
    Offline,

    /// <summary>The API refused the key (401) or the key has no access (403).</summary>
    Unauthorized,

    /// <summary>The API has no reading yet (404, or an empty answer).</summary>
    NoData,

    /// <summary>The request was refused (400), e.g. a period the API does not accept, or a period that ends before it begins.</summary>
    Invalid,

    /// <summary>Anything else (5xx, an answer that cannot be read).</summary>
    Failed,
}
