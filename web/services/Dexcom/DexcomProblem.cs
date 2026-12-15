namespace web.Services.Dexcom;

/// <summary>What kind of problem a <see cref="DexcomException"/> is. The glucose manager decides what to show from it.</summary>
public enum DexcomProblem
{
    /// <summary>Dexcom:BaseUrl is not an http(s) address, or the key the call needs (Dexcom:ApiKey or Dexcom:MasterKey) is empty.</summary>
    NotConfigured,

    /// <summary>The API could not be reached or did not answer in time.</summary>
    Offline,

    /// <summary>The API refused the key (401) or the key has no access (403), e.g. the master key on Family.</summary>
    Unauthorized,

    /// <summary>The member, follower or key does not exist (404).</summary>
    NotFound,

    /// <summary>The request was refused (400), e.g. a Dexcom login the API could not use, or a period that ends before it begins.</summary>
    Invalid,

    /// <summary>The name is already in use (409).</summary>
    Conflict,

    /// <summary>Anything else (5xx, a redirect, an answer that cannot be read).</summary>
    Failed,
}
