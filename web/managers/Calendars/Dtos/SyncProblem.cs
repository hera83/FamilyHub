namespace web.Managers.Calendars.Dtos;

public enum SyncProblem
{
    None,

    /// <summary>Google could not be reached, probably no internet.</summary>
    Offline,

    /// <summary>At least one account must be connected again.</summary>
    NeedsReconnect,

    /// <summary>Something else went wrong. Details are in the log.</summary>
    Failed,
}
