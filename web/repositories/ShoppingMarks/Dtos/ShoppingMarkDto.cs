using web.Data.Models;

namespace web.Repositories.ShoppingMarks.Dtos;

/// <summary>The marks on one grocery in one week.</summary>
/// <param name="Week">The Monday of the week.</param>
/// <param name="Key">The grocery's key, e.g. "mælk".</param>
public sealed record ShoppingMarkDto(DateOnly Week, string Key, ShoppingMarkFlags Marks);
