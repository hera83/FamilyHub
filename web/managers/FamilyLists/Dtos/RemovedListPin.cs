namespace web.Managers.FamilyLists.Dtos;

/// <summary>A removed PIN code, for "Fortryd".</summary>
public sealed class RemovedListPin
{
    internal RemovedListPin(Guid listId, string pinHash)
    {
        ListId = listId;
        PinHash = pinHash;
    }

    public Guid ListId { get; }

    internal string PinHash { get; }
}
