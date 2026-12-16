using web.Data.Models;
using web.Managers.FamilyLists.Dtos;
using web.Managers.FamilyLists.Interfaces;
using web.Managers.FamilyLists.Rules;
using web.Repositories.FamilyLists.Dtos;
using web.Repositories.FamilyLists.Interfaces;

namespace web.Managers.FamilyLists;

/// <summary>
/// The family's lists ("Lister"), shared by every screen (singleton): <see cref="Changed"/> tells the others when a list changes.
/// Every write reads the whole list, changes it with <see cref="ListEdits"/> and saves it under one lock, so two screens never
/// overwrite each other's items. The PIN code, the access and the waits are in <c>FamilyListManager.Pins.cs</c>.
/// Logs only ids and counts, never names, contents or codes.
/// </summary>
public sealed partial class FamilyListManager(
    IFamilyListRepository repository,
    IConfiguration configuration,
    TimeProvider time,
    ILogger<FamilyListManager> logger) : IFamilyListManager
{
    // One writer at a time: a write reads the whole list and saves it again.
    private readonly SemaphoreSlim gate = new(1, 1);

    public event Action<Guid>? Changed;

    public async Task<IReadOnlyList<FamilyListSummary>> GetSummariesAsync(CancellationToken cancellationToken = default)
    {
        var lists = await repository.GetAllAsync(cancellationToken);
        return FamilyListRules.OverviewOrder(lists.Select(l => l.ToSummary()));
    }

    public async Task<FamilyListOpenResult> OpenAsync(Guid id, ListAccess? access, CancellationToken cancellationToken = default)
    {
        var list = await repository.GetAsync(id, cancellationToken);
        if (list is null)
        {
            return FamilyListOpenResult.NotFound;
        }

        return HasAccess(list.Id, list.IsLocked, access)
            ? new FamilyListOpenResult(FamilyListOpenState.Open, list.ToSummary(), list)
            : new FamilyListOpenResult(FamilyListOpenState.Locked, list.ToSummary(), null);
    }

    public async Task<FamilyListDto> CreateAsync(FamilyListDraft draft, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);
        var list = new FamilyListDto
        {
            Name = RequireName(draft.Name),
            Date = draft.Date,
            Sections = Enum.IsDefined(draft.Template) ? draft.Template.Sections : ListTemplate.Empty.Sections,
        };

        FamilyListDto created;
        await gate.WaitAsync(cancellationToken);
        try
        {
            created = await repository.CreateAsync(list, cancellationToken: cancellationToken);
        }
        finally
        {
            gate.Release();
        }

        NotifyChanged(created.Id);
        return created;
    }

    public async Task<CopiedFamilyList?> CopyAsync(Guid id, ListAccess? access, CancellationToken cancellationToken = default)
    {
        FamilyListDto created;
        ListAccess? copyAccess = null;
        await gate.WaitAsync(cancellationToken);
        try
        {
            var list = await repository.GetAsync(id, cancellationToken);
            if (list is null || !HasAccess(list.Id, list.IsLocked, access))
            {
                return null;
            }

            // The copy keeps the code: a gift list copied for next year must not open for the children.
            var pinHash = list.IsLocked ? (await repository.GetLockAsync(id, cancellationToken))?.PinHash : null;
            created = await repository.CreateAsync(FamilyListRules.Copy(list), pinHash, cancellationToken);
            if (created.IsLocked)
            {
                copyAccess = IssueAccess(created.Id);
            }
        }
        finally
        {
            gate.Release();
        }

        NotifyChanged(created.Id);
        return new CopiedFamilyList(created, copyAccess);
    }

    public Task<FamilyListDto?> UpdateAsync(Guid id, ListAccess? access, string name, DateOnly? date, CancellationToken cancellationToken = default)
    {
        var cleaned = RequireName(name);
        return EditAsync(id, access, list => list with { Name = cleaned, Date = date }, cancellationToken);
    }

    public Task<FamilyListDto?> SetArchivedAsync(Guid id, ListAccess? access, bool archived, CancellationToken cancellationToken = default) =>
        EditAsync(id, access, list => list with
        {
            ArchivedAt = archived ? list.ArchivedAt ?? time.GetUtcNow().UtcDateTime : null,
        }, cancellationToken);

    public async Task<DeletedFamilyList?> DeleteAsync(Guid id, ListAccess? access, CancellationToken cancellationToken = default)
    {
        DeletedFamilyList deleted;
        await gate.WaitAsync(cancellationToken);
        try
        {
            var list = await repository.GetAsync(id, cancellationToken);
            if (list is null || !HasAccess(list.Id, list.IsLocked, access))
            {
                return null;
            }

            var pinHash = list.IsLocked ? (await repository.GetLockAsync(id, cancellationToken))?.PinHash : null;
            if (!await repository.DeleteAsync(id, cancellationToken))
            {
                return null;
            }

            ForgetList(id);
            deleted = new DeletedFamilyList(list, pinHash);
        }
        finally
        {
            gate.Release();
        }

        NotifyChanged(id);
        return deleted;
    }

    public async Task<bool> RestoreAsync(DeletedFamilyList deleted, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(deleted);
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (await repository.GetLockAsync(deleted.List.Id, cancellationToken) is not null)
            {
                return false;
            }

            await repository.CreateAsync(deleted.List, deleted.PinHash, cancellationToken);
        }
        finally
        {
            gate.Release();
        }

        NotifyChanged(deleted.List.Id);
        return true;
    }

    public Task<FamilyListDto?> AddSectionAsync(Guid listId, ListAccess? access, string? name, ListSectionKind kind, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Ukendt type afsnit.");
        }

        var section = new ListSectionDto { Name = FamilyListRules.CleanSectionName(name) ?? kind.Label, Kind = kind };
        return EditAsync(listId, access, list =>
        {
            EnsureRoomForSections(list, 1);
            return list.InsertSection(section);
        }, cancellationToken);
    }

    public Task<FamilyListDto?> RenameSectionAsync(Guid listId, ListAccess? access, Guid sectionId, string name, CancellationToken cancellationToken = default)
    {
        var cleaned = FamilyListRules.CleanSectionName(name) ?? throw new ArgumentException("Skriv et navn på afsnittet.", nameof(name));
        return EditAsync(listId, access, list =>
            list.FindSection(sectionId) is { } section ? list.ReplaceSection(section with { Name = cleaned }) : null, cancellationToken);
    }

    public Task<FamilyListDto?> MoveSectionAsync(Guid listId, ListAccess? access, Guid sectionId, int offset, CancellationToken cancellationToken = default) =>
        EditAsync(listId, access, list => list.MoveSection(sectionId, offset), cancellationToken);

    public async Task<RemovedListSection?> RemoveSectionAsync(Guid listId, ListAccess? access, Guid sectionId, CancellationToken cancellationToken = default)
    {
        var result = await EditAsync(listId, access, list =>
        {
            if (list.FindSection(sectionId) is null)
            {
                return null;
            }

            // The list always has a place for new items.
            if (list.Sections.Count == 1)
            {
                throw new ArgumentException("En liste skal have mindst ét afsnit.", nameof(sectionId));
            }

            return list.RemoveSection(sectionId);
        }, cancellationToken);

        return result?.Result;
    }

    public Task<FamilyListDto?> RestoreSectionAsync(RemovedListSection removed, ListAccess? access, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(removed);
        return EditAsync(removed.ListId, access, list =>
        {
            if (list.FindSection(removed.Section.Id) is not null || removed.Section.Items.Any(i => list.FindItem(i.Id) is not null))
            {
                return null;
            }

            EnsureRoomForSections(list, 1);
            EnsureRoomForItems(list, removed.Section.Items.Count);
            return list.InsertSection(removed.Section, removed.Index);
        }, cancellationToken);
    }

    public Task<FamilyListDto?> AddItemAsync(Guid listId, ListAccess? access, Guid sectionId, ListItemDraft draft, CancellationToken cancellationToken = default)
    {
        RequireItem(draft);
        return EditAsync(listId, access, list =>
        {
            if (list.FindSection(sectionId) is not { } section)
            {
                return null;
            }

            EnsureRoomForItems(list, 1);
            return list.InsertItem(sectionId, draft.ToItem(section.Kind)!);
        }, cancellationToken);
    }

    public Task<FamilyListDto?> AddItemsAsync(Guid listId, ListAccess? access, Guid sectionId, IReadOnlyList<ListItemDraft> drafts, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(drafts);
        if (drafts.Count == 0)
        {
            throw new ArgumentException("Vælg mindst ét punkt.", nameof(drafts));
        }

        foreach (var draft in drafts)
        {
            RequireItem(draft);
        }

        return EditAsync(listId, access, list =>
        {
            if (list.FindSection(sectionId) is not { } section)
            {
                return null;
            }

            EnsureRoomForItems(list, drafts.Count);
            return drafts.Aggregate(list, (changed, draft) => changed.InsertItem(sectionId, draft.ToItem(section.Kind)!)!);
        }, cancellationToken);
    }

    public async Task<IReadOnlyList<WishList>> GetWishListsAsync(CancellationToken cancellationToken = default) =>
        FamilyListRules.WishLists(await repository.GetAllAsync(cancellationToken));

    public Task<FamilyListDto?> UpdateItemAsync(Guid listId, ListAccess? access, Guid itemId, ListItemDraft draft, CancellationToken cancellationToken = default)
    {
        RequireItem(draft);
        return EditAsync(listId, access, list =>
        {
            if (list.FindItem(itemId) is not { } found || list.FindSection(draft.SectionId ?? found.Section.Id) is not { } target)
            {
                return null;
            }

            return list.ReplaceItem(draft.ToItem(target.Kind, found.Item)!, target.Id);
        }, cancellationToken);
    }

    public Task<FamilyListDto?> SetItemStatusAsync(Guid listId, ListAccess? access, Guid itemId, ListItemStatus status, CancellationToken cancellationToken = default) =>
        EditAsync(listId, access, list =>
        {
            if (list.FindItem(itemId) is not { } found)
            {
                return null;
            }

            if (!found.Section.Kind.Statuses.Contains(status))
            {
                throw new ArgumentException("Den status passer ikke til afsnittet.", nameof(status));
            }

            return list.ReplaceItem(found.Item with { Status = status }, found.Section.Id);
        }, cancellationToken);

    public async Task<RemovedListItem?> RemoveItemAsync(Guid listId, ListAccess? access, Guid itemId, CancellationToken cancellationToken = default)
    {
        var result = await EditAsync(listId, access, list => list.RemoveItem(itemId), cancellationToken);
        return result?.Result;
    }

    public Task<FamilyListDto?> RestoreItemAsync(RemovedListItem removed, ListAccess? access, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(removed);
        return EditAsync(removed.ListId, access, list =>
        {
            if (list.FindItem(removed.Item.Id) is not null || list.FindSection(removed.SectionId) is null)
            {
                return null;
            }

            EnsureRoomForItems(list, 1);
            return list.InsertItem(removed.SectionId, removed.Item, removed.Index);
        }, cancellationToken);
    }

    /// <summary>Reads the list, changes it and saves it under the lock. Null when the list is gone, locked without access, or <paramref name="edit"/> gives null.</summary>
    private async Task<FamilyListDto?> EditAsync(Guid listId, ListAccess? access, Func<FamilyListDto, FamilyListDto?> edit, CancellationToken cancellationToken)
    {
        var result = await EditAsync(listId, access, list => edit(list) is { } changed ? (changed, true) : ((FamilyListDto, bool)?)null, cancellationToken);
        return result?.Saved;
    }

    private async Task<(FamilyListDto Saved, T Result)?> EditAsync<T>(
        Guid listId,
        ListAccess? access,
        Func<FamilyListDto, (FamilyListDto List, T Result)?> edit,
        CancellationToken cancellationToken)
    {
        FamilyListDto saved;
        T result;
        await gate.WaitAsync(cancellationToken);
        try
        {
            var list = await repository.GetAsync(listId, cancellationToken);
            if (list is null || !HasAccess(list.Id, list.IsLocked, access) || edit(list) is not { } changed)
            {
                return null;
            }

            var stored = await repository.SaveAsync(changed.List, cancellationToken);
            if (stored is null)
            {
                return null;
            }

            (saved, result) = (stored, changed.Result);
        }
        finally
        {
            gate.Release();
        }

        NotifyChanged(listId);
        return (saved, result);
    }

    private static string RequireName(string? name) =>
        FamilyListRules.CleanName(name) ?? throw new ArgumentException("Skriv et navn på listen.", nameof(name));

    private static void RequireItem(ListItemDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        if (FamilyListRules.CleanText(draft.Text) is null)
        {
            throw new ArgumentException("Skriv punktet.", nameof(draft));
        }

        if (!FamilyListRules.IsValidAmount(draft.Amount))
        {
            throw new ArgumentException("Beløbet skal være mellem 0 og 10.000.000 kr.", nameof(draft));
        }
    }

    private static void EnsureRoomForSections(FamilyListDto list, int more)
    {
        if (list.Sections.Count + more > FamilyListRules.MaxSections)
        {
            throw new ArgumentException($"En liste kan højst have {FamilyListRules.MaxSections} afsnit.");
        }
    }

    private static void EnsureRoomForItems(FamilyListDto list, int more)
    {
        if (FamilyListRules.ItemCount(list) + more > FamilyListRules.MaxItems)
        {
            throw new ArgumentException($"En liste kan højst have {FamilyListRules.MaxItems} punkter.");
        }
    }

    private void NotifyChanged(Guid listId)
    {
        try
        {
            Changed?.Invoke(listId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "A FamilyListManager.Changed handler failed");
        }
    }
}
