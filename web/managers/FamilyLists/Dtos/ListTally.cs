namespace web.Managers.FamilyLists.Dtos;

/// <summary>
/// How far a list has come: its items, and how many of them still need something – open checklist items, guests who
/// have not answered and gifts that are not wrapped. Wishes never count as missing.
/// </summary>
public sealed record ListTally(int Items, int Missing);
