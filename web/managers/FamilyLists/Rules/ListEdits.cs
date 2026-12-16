using web.Data.Models;
using web.Managers.FamilyLists.Dtos;
using web.Repositories.FamilyLists.Dtos;

namespace web.Managers.FamilyLists.Rules;

/// <summary>
/// Changes to a list as pure functions: each gives a new list (the Dtos are never changed), or null when the section or item
/// is not on the list. The manager saves the result. Unit-tested.
/// </summary>
public static class ListEdits
{
    extension(FamilyListDto list)
    {
        /// <summary>The overview's line: name, date, lock and archive, and the tally only when the list is not locked.</summary>
        public FamilyListSummary ToSummary() =>
            new(list.Id, list.Name, list.Date, list.IsLocked, list.ArchivedAt, list.UpdatedAt, list.IsLocked ? null : FamilyListRules.Tally(list));

        /// <summary>The section with the id, or null.</summary>
        public ListSectionDto? FindSection(Guid sectionId) => list.Sections.FirstOrDefault(s => s.Id == sectionId);

        /// <summary>The item with the id, its section and its place in the section, or null.</summary>
        public (ListSectionDto Section, int Index, ListItemDto Item)? FindItem(Guid itemId)
        {
            foreach (var section in list.Sections)
            {
                for (var i = 0; i < section.Items.Count; i++)
                {
                    if (section.Items[i].Id == itemId)
                    {
                        return (section, i, section.Items[i]);
                    }
                }
            }

            return null;
        }

        /// <summary>A section added at <paramref name="index"/> (clamped; null = last).</summary>
        public FamilyListDto InsertSection(ListSectionDto section, int? index = null)
        {
            var sections = list.Sections.ToList();
            sections.Insert(Math.Clamp(index ?? sections.Count, 0, sections.Count), section);
            return list with { Sections = sections };
        }

        /// <summary>The section with the same id replaced, or null when it is not on the list.</summary>
        public FamilyListDto? ReplaceSection(ListSectionDto section)
        {
            var index = list.Sections.ToList().FindIndex(s => s.Id == section.Id);
            if (index < 0)
            {
                return null;
            }

            var sections = list.Sections.ToList();
            sections[index] = section;
            return list with { Sections = sections };
        }

        /// <summary>The section moved <paramref name="offset"/> places, stopping at the ends. Null when it is not on the list.</summary>
        public FamilyListDto? MoveSection(Guid sectionId, int offset)
        {
            var sections = list.Sections.ToList();
            var index = sections.FindIndex(s => s.Id == sectionId);
            if (index < 0)
            {
                return null;
            }

            var section = sections[index];
            sections.RemoveAt(index);
            sections.Insert(Math.Clamp(index + offset, 0, sections.Count), section);
            return list with { Sections = sections };
        }

        /// <summary>The list without the section, and the section with its place for "Fortryd". Null when it is not on the list.</summary>
        public (FamilyListDto List, RemovedListSection Removed)? RemoveSection(Guid sectionId)
        {
            var sections = list.Sections.ToList();
            var index = sections.FindIndex(s => s.Id == sectionId);
            if (index < 0)
            {
                return null;
            }

            var section = sections[index];
            sections.RemoveAt(index);
            return (list with { Sections = sections }, new RemovedListSection(list.Id, index, section));
        }

        /// <summary>An item added to the section at <paramref name="index"/> (clamped; null = last). Null when the section is not on the list.</summary>
        public FamilyListDto? InsertItem(Guid sectionId, ListItemDto item, int? index = null)
        {
            if (list.FindSection(sectionId) is not { } section)
            {
                return null;
            }

            var items = section.Items.ToList();
            items.Insert(Math.Clamp(index ?? items.Count, 0, items.Count), item);
            return list.ReplaceSection(section with { Items = items });
        }

        /// <summary>
        /// The item replaced by <paramref name="item"/> (same id): in its place when it stays in its section, last in
        /// <paramref name="targetSectionId"/> when it moves. Null when the item or the target section is not on the list.
        /// </summary>
        public FamilyListDto? ReplaceItem(ListItemDto item, Guid targetSectionId)
        {
            if (list.FindItem(item.Id) is not { } found || list.FindSection(targetSectionId) is null)
            {
                return null;
            }

            if (found.Section.Id == targetSectionId)
            {
                var items = found.Section.Items.ToList();
                items[found.Index] = item;
                return list.ReplaceSection(found.Section with { Items = items });
            }

            return list.RemoveItem(item.Id)?.List.InsertItem(targetSectionId, item);
        }

        /// <summary>The list without the item, and the item with its place for "Fortryd". Null when it is not on the list.</summary>
        public (FamilyListDto List, RemovedListItem Removed)? RemoveItem(Guid itemId)
        {
            if (list.FindItem(itemId) is not { } found)
            {
                return null;
            }

            var items = found.Section.Items.ToList();
            items.RemoveAt(found.Index);
            var changed = list.ReplaceSection(found.Section with { Items = items })!;
            return (changed, new RemovedListItem(list.Id, found.Section.Id, found.Index, found.Item));
        }
    }

    extension(ListItemDraft draft)
    {
        /// <summary>
        /// The draft as an item in a section of <paramref name="kind"/>: cleaned, the count only for guests, a status the kind has
        /// (the draft's, else the existing item's, else the kind's first) and the amount rounded to øre. Keeps the existing item's
        /// id and creation time. Null when there is no text.
        /// </summary>
        public ListItemDto? ToItem(ListSectionKind kind, ListItemDto? existing = null)
        {
            if (FamilyListRules.CleanText(draft.Text) is not { } text)
            {
                return null;
            }

            return new ListItemDto
            {
                Id = existing?.Id ?? Guid.CreateVersion7(),
                Text = text,
                Note = FamilyListRules.CleanNote(draft.Note),
                Person = draft.MemberId is null ? FamilyListRules.CleanPerson(draft.Person) : "",
                MemberId = draft.MemberId,
                Amount = FamilyListRules.RoundAmount(draft.Amount),
                Count = FamilyListRules.CleanCount(draft.Count, kind),
                Status = kind.StatusFor(draft.Status ?? existing?.Status),
                CreatedAt = existing?.CreatedAt ?? default,
            };
        }
    }
}
