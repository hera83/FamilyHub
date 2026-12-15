namespace web.Services.RecipeBook;

/// <summary>What kind of problem a <see cref="RecipeBookException"/> is. The meal plan decides what to show from it.</summary>
public enum RecipeBookProblem
{
    /// <summary>RecipeBook:ApiKey is empty, or RecipeBook:BaseUrl is not an http(s) address.</summary>
    NotConfigured,

    /// <summary>The recipe book could not be reached or did not answer in time. Probably no internet, or it is down.</summary>
    Offline,

    /// <summary>The recipe book refused the key (401) or the key has no access (403).</summary>
    Unauthorized,

    /// <summary>The recipe, category or photo does not exist (any more) (404).</summary>
    NotFound,

    /// <summary>The data was refused (400, 413, 422). See <see cref="RecipeBookException.FieldErrors"/>.</summary>
    Invalid,

    /// <summary>Clashes with something that exists, e.g. a category name already in use (409).</summary>
    Conflict,

    /// <summary>Anything else (5xx, an answer that cannot be read).</summary>
    Failed,
}
