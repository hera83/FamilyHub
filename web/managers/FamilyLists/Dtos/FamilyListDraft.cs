namespace web.Managers.FamilyLists.Dtos;

/// <summary>A new list: name, an optional date and what it starts with.</summary>
public sealed record FamilyListDraft(string Name, DateOnly? Date = null, ListTemplate Template = ListTemplate.Empty);
