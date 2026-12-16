namespace web.Managers.FamilyLists.Dtos;

/// <summary>How a PIN code (the list's or the master PIN) was received.</summary>
public enum PinAttemptResult
{
    /// <summary>Right code: <see cref="PinAttempt.Access"/> opens the list on this screen.</summary>
    Unlocked,

    /// <summary>Wrong code.</summary>
    WrongPin,

    /// <summary>Too many wrong codes: wait <see cref="PinAttempt.RetryAfter"/>. The code was not tried.</summary>
    Throttled,

    /// <summary>The list does not exist (any more).</summary>
    NotFound,

    /// <summary>The list has no PIN code (any more).</summary>
    NotLocked,

    /// <summary>"Glemt koden?" cannot be used: no valid master PIN is set up in Lists:MasterPin.</summary>
    Unavailable,
}
