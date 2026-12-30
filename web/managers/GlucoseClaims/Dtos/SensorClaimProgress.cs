namespace web.Managers.GlucoseClaims.Dtos;

/// <summary>Where a claim is, as the family sees it (<c>SensorClaimRules.Progress</c>).</summary>
public enum SensorClaimProgress
{
    /// <summary>»Venter på oplysningerne til reklamation«: the member's details are not filled in (or not valid).</summary>
    WaitingForDetails,

    /// <summary>»Udfyldes snart«: in the queue.</summary>
    Queued,

    /// <summary>»Prøver igen …«: the form could not be reached or was too slow; it is tried again later.</summary>
    Retrying,

    /// <summary>»Udfyldes nu«.</summary>
    Filling,

    /// <summary>»Udfyldt, ikke sendt«.</summary>
    Filled,

    /// <summary>»Kunne ikke udfyldes«, with the reason and »Prøv igen«.</summary>
    Failed,

    /// <summary>»Blev ikke sendt«: »Send« was pressed, but nothing was sent. The reason is in the problem, and it can be sent again.</summary>
    NotSent,

    /// <summary>»Testet, ikke sendt«: »Send« was pressed outside production. It is still filled, and can be sent.</summary>
    Tested,

    /// <summary>»Sendes snart«: waiting for the background job.</summary>
    SendQueued,

    /// <summary>»Sendes nu«.</summary>
    Sending,

    /// <summary>»Sendt i dag kl. 14:30«.</summary>
    Sent,

    /// <summary>»Måske sendt …«: it left Family Hub, but nobody knows whether it was received.</summary>
    SendUnconfirmed,
}
