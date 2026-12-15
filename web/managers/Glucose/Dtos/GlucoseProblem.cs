namespace web.Managers.Glucose.Dtos;

/// <summary>Why the readings could not be fetched: shown with an InfoBox, never with toasts.</summary>
public enum GlucoseProblem
{
    None,

    /// <summary>No address or key (Dexcom:BaseUrl, Dexcom:ApiKey).</summary>
    NotConfigured,

    /// <summary>The API could not be reached.</summary>
    Offline,

    /// <summary>The API rejected the key.</summary>
    Unauthorized,

    /// <summary>The family has no members in the API yet.</summary>
    NoMembers,

    /// <summary>No member has the name in Dexcom:MemberName.</summary>
    MemberNotFound,

    /// <summary>The family has several members, and Dexcom:MemberName is empty.</summary>
    MemberNotChosen,

    /// <summary>Dexcom refuses the member's login (the member is passive): the stored readings are shown, but no new ones arrive.</summary>
    LoginRejected,

    /// <summary>Anything else; details are in the log.</summary>
    Failed,
}
