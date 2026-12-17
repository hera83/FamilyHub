namespace web.Managers.PrintJobs.Dtos;

/// <summary>What kind of problem a <see cref="PrintException"/> is. The screens decide what to show from it.</summary>
public enum PrintProblem
{
    /// <summary>Print:ApiKey is empty, or Print:BaseUrl is not an http(s) address.</summary>
    NotConfigured,

    /// <summary>The print server could not be reached or did not answer in time: it is down, or the address is wrong.</summary>
    Offline,

    /// <summary>The print server refused the key (401) or the key has no access (403).</summary>
    Unauthorized,

    /// <summary>No printer chosen (Print:PrinterId) and the print server has none, or several.</summary>
    NoPrinter,

    /// <summary>The printer or print job does not exist (any more) (404).</summary>
    NotFound,

    /// <summary>The document or the options were refused (400, 413, 422), by Family Hub before sending or by the print server.</summary>
    Invalid,

    /// <summary>Not possible right now: the printer is switched off in the print server, or the job is being sent or already done (409).</summary>
    Conflict,

    /// <summary>The print server is up, but the printer does not answer (502, 503, 504).</summary>
    PrinterUnavailable,

    /// <summary>Anything else (5xx, an answer that cannot be read).</summary>
    Failed,
}
