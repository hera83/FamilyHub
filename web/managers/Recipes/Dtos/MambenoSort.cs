namespace web.Managers.Recipes.Dtos;

/// <summary>Sort order for <see cref="MambenoQuery"/>.</summary>
public enum MambenoSort
{
    /// <summary>A–Å.</summary>
    Title,

    /// <summary>Newest change first.</summary>
    LastModified,

    /// <summary>Fastest first.</summary>
    TotalTime,
}
