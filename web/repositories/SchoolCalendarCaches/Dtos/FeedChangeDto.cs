using System.Text.Json.Serialization;

namespace web.Repositories.SchoolCalendarCaches.Dtos;

/// <summary>
/// A lesson that changed in the school's calendar since the family last looked – kept until someone taps "Markér som set"
/// or the day has passed. <see cref="Before"/> is how it was when first seen changing, <see cref="After"/> how it is now.
/// </summary>
public sealed record FeedChangeDto(string Key, FeedEventDto? Before, FeedEventDto? After, DateTimeOffset DetectedAt)
{
    [JsonIgnore]
    public FeedChangeKind Kind => (Before, After) switch
    {
        (null, _) => FeedChangeKind.Added,
        (_, null) => FeedChangeKind.Cancelled,
        var (b, a) when b.Start != a.Start || b.End != a.End => FeedChangeKind.Moved,
        _ => FeedChangeKind.Changed,
    };

    /// <summary>The lesson as it is now – or as it was, when cancelled.</summary>
    [JsonIgnore]
    public FeedEventDto Shown => After ?? Before!;

    [JsonIgnore]
    public DateOnly Date => DateOnly.FromDateTime(Shown.Start);
}
