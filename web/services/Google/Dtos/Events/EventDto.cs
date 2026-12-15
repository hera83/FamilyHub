namespace web.Services.Google.Dtos.Events;

/// <summary>An event as Google sends it (only the fields Family Hub asks for).</summary>
public sealed record EventDto
{
    public string? Id { get; init; }

    /// <summary>confirmed, tentative or cancelled.</summary>
    public string? Status { get; init; }

    public string? Summary { get; init; }

    public string? Location { get; init; }

    public string? Description { get; init; }

    public EventTimeDto? Start { get; init; }

    public EventTimeDto? End { get; init; }

    /// <summary>default, birthday, fromGmail, workingLocation …</summary>
    public string? EventType { get; init; }

    public string? RecurringEventId { get; init; }

    public OrganizerDto? Organizer { get; init; }

    public bool GuestsCanModify { get; init; }

    public bool Locked { get; init; }
}
