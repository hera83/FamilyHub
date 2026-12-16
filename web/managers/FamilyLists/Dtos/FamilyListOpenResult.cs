using web.Repositories.FamilyLists.Dtos;

namespace web.Managers.FamilyLists.Dtos;

/// <summary>
/// An opened list: <see cref="Summary"/> when it exists (also when locked, for the lock screen), and <see cref="List"/> with
/// sections and items only when <see cref="State"/> is <see cref="FamilyListOpenState.Open"/>.
/// </summary>
public sealed record FamilyListOpenResult(FamilyListOpenState State, FamilyListSummary? Summary, FamilyListDto? List)
{
    public static FamilyListOpenResult NotFound { get; } = new(FamilyListOpenState.NotFound, null, null);
}
