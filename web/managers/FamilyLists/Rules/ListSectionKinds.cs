using web.Data.Models;

namespace web.Managers.FamilyLists.Rules;

/// <summary>The section kinds and their statuses – names, order and which status belongs where. Pure functions, unit-tested.</summary>
public static class ListSectionKinds
{
    /// <summary>The order they are offered in.</summary>
    public static IReadOnlyList<ListSectionKind> All { get; } =
        [ListSectionKind.Checklist, ListSectionKind.Guests, ListSectionKind.Gifts, ListSectionKind.Wishes];

    extension(ListSectionKind kind)
    {
        /// <summary>"Tjekliste", "Gæster", "Gaver", "Ønsker".</summary>
        public string Label => kind switch
        {
            ListSectionKind.Guests => "Gæster",
            ListSectionKind.Gifts => "Gaver",
            ListSectionKind.Wishes => "Ønsker",
            _ => "Tjekliste",
        };

        /// <summary>The statuses an item in the section can have, in the order they follow each other. Wishes have one.</summary>
        public IReadOnlyList<ListItemStatus> Statuses => kind switch
        {
            ListSectionKind.Guests => [ListItemStatus.Pending, ListItemStatus.Coming, ListItemStatus.NotComing],
            ListSectionKind.Gifts => [ListItemStatus.Idea, ListItemStatus.Bought, ListItemStatus.Wrapped],
            ListSectionKind.Wishes => [ListItemStatus.Open],
            _ => [ListItemStatus.Open, ListItemStatus.Done],
        };

        /// <summary>The status a new item gets (and every item in a copy): open, no answer yet, an idea.</summary>
        public ListItemStatus DefaultStatus => kind.Statuses[0];

        /// <summary>Only guests have a count (how many people).</summary>
        public bool HasCount => kind == ListSectionKind.Guests;

        /// <summary><paramref name="status"/> when the kind has it, otherwise the kind's default (an item moved to another kind).</summary>
        public ListItemStatus StatusFor(ListItemStatus? status) =>
            status is { } s && kind.Statuses.Contains(s) ? s : kind.DefaultStatus;

        /// <summary>The item still needs something: open, no answer, or not wrapped yet. Never for wishes.</summary>
        public bool IsMissing(ListItemStatus status) => kind switch
        {
            ListSectionKind.Checklist => kind.StatusFor(status) == ListItemStatus.Open,
            ListSectionKind.Guests => kind.StatusFor(status) == ListItemStatus.Pending,
            ListSectionKind.Gifts => kind.StatusFor(status) != ListItemStatus.Wrapped,
            _ => false,
        };

        /// <summary>Ticked off: crossed out and sunk to the bottom. Only checklist items.</summary>
        public bool IsDone(ListItemStatus status) =>
            kind == ListSectionKind.Checklist && kind.StatusFor(status) == ListItemStatus.Done;

        /// <summary>Ticked off, or a gift that is wrapped: nothing more to do, so it goes to the bottom.</summary>
        public bool SinksToBottom(ListItemStatus status) =>
            kind.IsDone(status) || (kind == ListSectionKind.Gifts && kind.StatusFor(status) == ListItemStatus.Wrapped);
    }

    extension(ListItemStatus status)
    {
        /// <summary>"Åben", "Klaret", "Mangler svar", "Kommer", "Kommer ikke", "Idé", "Købt", "Pakket ind".</summary>
        public string Label => status switch
        {
            ListItemStatus.Done => "Klaret",
            ListItemStatus.Pending => "Mangler svar",
            ListItemStatus.Coming => "Kommer",
            ListItemStatus.NotComing => "Kommer ikke",
            ListItemStatus.Idea => "Idé",
            ListItemStatus.Bought => "Købt",
            ListItemStatus.Wrapped => "Pakket ind",
            _ => "Åben",
        };
    }
}
