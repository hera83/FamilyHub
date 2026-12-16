using web.Repositories.FamilyLists.Dtos;

namespace web.Managers.FamilyLists.Dtos;

/// <summary>A deleted list, for "Fortryd": the manager puts it back as it was, with its PIN code.</summary>
public sealed class DeletedFamilyList
{
    internal DeletedFamilyList(FamilyListDto list, string? pinHash)
    {
        List = list;
        PinHash = pinHash;
    }

    public FamilyListDto List { get; }

    internal string? PinHash { get; }
}
