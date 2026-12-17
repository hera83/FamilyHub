namespace web.Managers.PrintJobs.Dtos;

/// <summary>Which call to the print server failed: a 404 or a 409 means different things for a printer and a job.</summary>
public enum PrintCall
{
    /// <summary>The health check with the printers.</summary>
    Health,

    /// <summary>Sending a document to a printer.</summary>
    Submit,

    /// <summary>Reading one job or the job list.</summary>
    Job,

    /// <summary>Cancelling a job.</summary>
    Cancel,
}
