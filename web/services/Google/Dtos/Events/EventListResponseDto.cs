namespace web.Services.Google.Dtos.Events;

/// <summary>One page of events.</summary>
public sealed class EventListResponseDto
{
    public List<EventDto>? Items { get; init; }

    public string? NextPageToken { get; init; }
}
