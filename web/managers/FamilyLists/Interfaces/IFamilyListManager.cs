using web.Data.Models;
using web.Managers.FamilyLists.Dtos;
using web.Repositories.FamilyLists.Dtos;

namespace web.Managers.FamilyLists.Interfaces;

/// <summary>
/// The family's lists ("Lister"): lists with sections and items, and the PIN code that keeps a list's content from the children.
/// The manager is the only gatekeeper: the content of a locked list only leaves it together with a valid <see cref="ListAccess"/>.
/// Every write to a locked list needs the access too. Writes return the list as saved, or null when it does not exist (any more)
/// or is locked without access. Wrong input (an empty name, a code that is not 4 digits, a list that is full) throws
/// <see cref="ArgumentException"/> with a Danish message; the screens prevent it.
/// </summary>
public interface IFamilyListManager
{
    /// <summary>A list was created, changed, locked, unlocked for good, archived, deleted or put back. The list's id.</summary>
    event Action<Guid>? Changed;

    /// <summary>A valid master PIN is set up in Lists:MasterPin, so "Glemt koden?" can be used.</summary>
    bool IsMasterPinConfigured { get; }

    /// <summary>Every list for the overview (see <see cref="Rules.FamilyListRules.OverviewOrder"/>). Locked lists without content.</summary>
    Task<IReadOnlyList<FamilyListSummary>> GetSummariesAsync(CancellationToken cancellationToken = default);

    /// <summary>One list: the whole list when it is not locked or <paramref name="access"/> opens it, otherwise only name and date.</summary>
    Task<FamilyListOpenResult> OpenAsync(Guid id, ListAccess? access, CancellationToken cancellationToken = default);

    /// <summary>The access still opens its list (not locked, expired or revoked by a new code).</summary>
    bool IsValid(ListAccess? access);

    /// <summary>Tries the list's PIN code. Too many wrong codes make every screen wait (see <see cref="Rules.FamilyListRules.PinWait"/>).</summary>
    Task<PinAttempt> UnlockAsync(Guid id, string pin, CancellationToken cancellationToken = default);

    /// <summary>Locks the list on this screen again: the access stops working. Other screens keep theirs.</summary>
    void Lock(ListAccess? access);

    /// <summary>"Glemt koden?": the master PIN sets a new code on a locked list. Every other screen's access stops working.</summary>
    Task<PinAttempt> ResetPinAsync(Guid id, string masterPin, string newPin, CancellationToken cancellationToken = default);

    /// <summary>
    /// "Lås med pinkode" or "Skift pinkode": sets the code (4 digits). Changing it needs access, not the old code. Every other
    /// screen's access stops working; the returned access keeps the list open here. Null when the list is gone or locked without access.
    /// </summary>
    Task<ListAccess?> SetPinAsync(Guid id, ListAccess? access, string newPin, CancellationToken cancellationToken = default);

    /// <summary>"Fjern pinkode": the list is open for everybody. The removed code is for "Fortryd". Null when not locked or no access.</summary>
    Task<RemovedListPin?> RemovePinAsync(Guid id, ListAccess? access, CancellationToken cancellationToken = default);

    /// <summary>"Fortryd": the removed code again, with access for this screen. Null when the list is gone or has got another code.</summary>
    Task<ListAccess?> RestorePinAsync(RemovedListPin removed, CancellationToken cancellationToken = default);

    /// <summary>A new list with the template's sections. Not locked.</summary>
    Task<FamilyListDto> CreateAsync(FamilyListDraft draft, CancellationToken cancellationToken = default);

    /// <summary>A copy (see <see cref="Rules.FamilyListRules.Copy"/>). It keeps the code, and this screen gets access to it.</summary>
    Task<CopiedFamilyList?> CopyAsync(Guid id, ListAccess? access, CancellationToken cancellationToken = default);

    /// <summary>New name and date (null = no date).</summary>
    Task<FamilyListDto?> UpdateAsync(Guid id, ListAccess? access, string name, DateOnly? date, CancellationToken cancellationToken = default);

    /// <summary>To the archive or back. An archived list keeps everything.</summary>
    Task<FamilyListDto?> SetArchivedAsync(Guid id, ListAccess? access, bool archived, CancellationToken cancellationToken = default);

    /// <summary>Deletes the list with everything on it. The deleted list is for "Fortryd".</summary>
    Task<DeletedFamilyList?> DeleteAsync(Guid id, ListAccess? access, CancellationToken cancellationToken = default);

    /// <summary>"Fortryd": the deleted list back as it was, with its code. False when a list with the id exists.</summary>
    Task<bool> RestoreAsync(DeletedFamilyList deleted, CancellationToken cancellationToken = default);

    /// <summary>A new, empty section last. An empty name gives the kind's name ("Gæster").</summary>
    Task<FamilyListDto?> AddSectionAsync(Guid listId, ListAccess? access, string? name, ListSectionKind kind, CancellationToken cancellationToken = default);

    Task<FamilyListDto?> RenameSectionAsync(Guid listId, ListAccess? access, Guid sectionId, string name, CancellationToken cancellationToken = default);

    /// <summary>Moves the section <paramref name="offset"/> places (-1 = to the left, 1 = to the right), stopping at the ends.</summary>
    Task<FamilyListDto?> MoveSectionAsync(Guid listId, ListAccess? access, Guid sectionId, int offset, CancellationToken cancellationToken = default);

    /// <summary>Removes the section with its items. The removed section is for "Fortryd".</summary>
    Task<RemovedListSection?> RemoveSectionAsync(Guid listId, ListAccess? access, Guid sectionId, CancellationToken cancellationToken = default);

    /// <summary>"Fortryd": the section back where it was. Null when the list is gone, locked without access, or the section exists.</summary>
    Task<FamilyListDto?> RestoreSectionAsync(RemovedListSection removed, ListAccess? access, CancellationToken cancellationToken = default);

    /// <summary>A new item last in the section.</summary>
    Task<FamilyListDto?> AddItemAsync(Guid listId, ListAccess? access, Guid sectionId, ListItemDraft draft, CancellationToken cancellationToken = default);

    /// <summary>Several new items last in the section in one save, in the given order (wishes copied as gift ideas). At least one.</summary>
    Task<FamilyListDto?> AddItemsAsync(Guid listId, ListAccess? access, Guid sectionId, IReadOnlyList<ListItemDraft> drafts, CancellationToken cancellationToken = default);

    /// <summary>"Fra ønskeliste": the wishes on lists without a PIN code that are not archived (see <see cref="Rules.FamilyListRules.WishLists"/>).</summary>
    Task<IReadOnlyList<WishList>> GetWishListsAsync(CancellationToken cancellationToken = default);

    /// <summary>All the item's fields; <see cref="ListItemDraft.SectionId"/> moves it last in another section.</summary>
    Task<FamilyListDto?> UpdateItemAsync(Guid listId, ListAccess? access, Guid itemId, ListItemDraft draft, CancellationToken cancellationToken = default);

    /// <summary>Ticks off, answers or moves a gift on. The status must belong to the section's kind.</summary>
    Task<FamilyListDto?> SetItemStatusAsync(Guid listId, ListAccess? access, Guid itemId, ListItemStatus status, CancellationToken cancellationToken = default);

    /// <summary>Removes the item. The removed item is for "Fortryd".</summary>
    Task<RemovedListItem?> RemoveItemAsync(Guid listId, ListAccess? access, Guid itemId, CancellationToken cancellationToken = default);

    /// <summary>"Fortryd": the item back where it was. Null when the list or section is gone, locked without access, or the item exists.</summary>
    Task<FamilyListDto?> RestoreItemAsync(RemovedListItem removed, ListAccess? access, CancellationToken cancellationToken = default);
}
