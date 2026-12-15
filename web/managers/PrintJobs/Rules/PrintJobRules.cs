using web.Managers.PrintJobs.Dtos;

namespace web.Managers.PrintJobs.Rules;

/// <summary>The rules that belong to the print Dtos, so the Dtos stay plain data and the screens call them as before.</summary>
public static class PrintJobRules
{
    extension(PrintJobStatus status)
    {
        /// <summary>The Danish word for the status, for a badge or a line of text.</summary>
        public string Label() => status switch
        {
            PrintJobStatus.Queued => "I kø",
            PrintJobStatus.Processing => "Sendes til printeren",
            PrintJobStatus.Printing => "Udskriver",
            PrintJobStatus.Completed => "Udskrevet",
            PrintJobStatus.Failed => "Mislykkedes",
            PrintJobStatus.Canceled => "Annulleret",
            _ => status.ToString(),
        };

        public bool IsFinished() => status is PrintJobStatus.Completed or PrintJobStatus.Failed or PrintJobStatus.Canceled;
    }

    extension(PrintJob job)
    {
        /// <summary>The status in Danish ("Udskriver").</summary>
        public string StatusText => job.Status.Label();

        /// <summary>What needs attention, in Danish ("Printeren mangler papir."), or null when all is well.</summary>
        public string? Problem => PrintTexts.JobProblem(job);
    }

    extension(PrinterInfo printer)
    {
        /// <summary>What needs attention, in Danish ("Printeren mangler papir."), or null when all is well.</summary>
        public string? Problem => PrintTexts.PrinterProblem(printer);
    }
}
