namespace web.Repositories.FamilyLists.Dtos;

/// <summary>A list's lock: the PIN code's hash, or null when the list is not locked. Only the list's manager reads it.</summary>
public sealed record FamilyListLockDto(string? PinHash);
