namespace web.Managers.FamilyLists.Dtos;

/// <summary>
/// How far a list has come: its items, how many of them still need something – open checklist items, guests who have not
/// answered and gifts that are not wrapped – and how many are wishes, which are never done or missing.
/// </summary>
public sealed record ListTally(int Items, int Missing, int Wishes = 0);
