using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Print.Dtos;

/// <summary>The PDF to print and how. Only printerId and documentBase64 are required; every other field has a default.</summary>
public sealed class SubmitPrintJobsRequestDto
{
    /// <summary>Id (GUID) of a registered printer.</summary>
    [JsonPropertyName("printerId")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public Guid? PrinterId { get; set; }

    /// <summary>The PDF, base64-encoded. A data:application/pdf;base64, prefix is allowed. Anything that isn't a PDF is rejected.</summary>
    [JsonPropertyName("documentBase64")]
    public string DocumentBase64 { get; set; } = default!;

    /// <summary>Number of copies (1-99). Default 1.</summary>
    [JsonPropertyName("copies")]
    public int? Copies { get; set; }

    /// <summary>Print in color. Default false (black and white).</summary>
    [JsonPropertyName("color")]
    public bool? Color { get; set; }

    /// <summary>Print on both sides of the paper (flipped on the long edge, like a book). Default false.</summary>
    [JsonPropertyName("duplex")]
    public bool? Duplex { get; set; }

    /// <summary>Which pages to print, e.g. 2-9, 5, 1,3,5-7 or 3- (page 3 to the end). Default: all pages.</summary>
    [JsonPropertyName("pages")]
    public string? Pages { get; set; }

}
