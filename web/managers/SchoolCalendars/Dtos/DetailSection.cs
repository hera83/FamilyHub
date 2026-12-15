namespace web.Managers.SchoolCalendars.Dtos;

/// <summary>One part of a lesson's description: "Underviser" with the names – or, without a label, what the lesson is about.</summary>
public sealed record DetailSection(string? Label, IReadOnlyList<string> Lines);
