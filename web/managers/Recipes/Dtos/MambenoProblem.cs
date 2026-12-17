namespace web.Managers.Recipes.Dtos;

/// <summary>What kind of problem a <see cref="MambenoException"/> is. The inspiration list decides what to show from it.</summary>
public enum MambenoProblem
{
    /// <summary>Mambeno:ApiKey is empty, or Mambeno:BaseUrl is not an http(s) address.</summary>
    NotConfigured,

    /// <summary>The API could not be reached or did not answer in time.</summary>
    Offline,

    /// <summary>The API refused the key (401) or the key has no access (403).</summary>
    Unauthorized,

    /// <summary>The request was refused (400), e.g. a filter the API does not accept.</summary>
    Invalid,

    /// <summary>Anything else (5xx, an answer that cannot be read).</summary>
    Failed,
}
