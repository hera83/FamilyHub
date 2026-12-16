namespace web.Managers.FamilyLists.Dtos;

/// <summary>The answer to a PIN code. <see cref="Access"/> only when <see cref="Result"/> is <see cref="PinAttemptResult.Unlocked"/>.</summary>
public sealed record PinAttempt(PinAttemptResult Result, ListAccess? Access = null, TimeSpan? RetryAfter = null)
{
    public static PinAttempt NotFound { get; } = new(PinAttemptResult.NotFound);

    public static PinAttempt NotLocked { get; } = new(PinAttemptResult.NotLocked);

    public static PinAttempt Unavailable { get; } = new(PinAttemptResult.Unavailable);

    public static PinAttempt WrongPin { get; } = new(PinAttemptResult.WrongPin);
}
