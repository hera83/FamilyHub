namespace web.Managers.FamilyLists.Dtos;

/// <summary>
/// Access to one locked list on one screen: handed out by the manager when the PIN code is right and held by the screen
/// (the page) until it leaves the list. Only the manager can make one, and it stops working when the screen locks it, after
/// <see cref="Rules.FamilyListRules.AccessLifetime"/>, or when the list's code is set, changed or removed.
/// </summary>
public sealed class ListAccess
{
    internal ListAccess(Guid listId, Guid token)
    {
        ListId = listId;
        Token = token;
    }

    /// <summary>The list it opens. Never another one.</summary>
    public Guid ListId { get; }

    internal Guid Token { get; }
}
