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
}
