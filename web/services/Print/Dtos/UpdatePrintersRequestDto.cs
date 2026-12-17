using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Print.Dtos;

/// <summary>The changes. Every field is optional, and only the fields you send are changed.</summary>
public sealed class UpdatePrintersRequestDto
{
    /// <summary>Påkrævet sti-parameter. Sendes i URL, ikke i JSON-body.</summary>
    [JsonIgnore]
    public Guid Id { get; set; }

    /// <summary>New display name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>New note. Send an empty string to remove the note.</summary>
    [JsonPropertyName("note")]
    public string? Note { get; set; }

    /// <summary>false deactivates the printer, so nothing is printed on it until it's activated again; true activates it.</summary>
    [JsonPropertyName("isActive")]
    public bool? IsActive { get; set; }

    /// <summary>New IP address or hostname, if the printer has moved. The printer is read again at the new address, and it must be the same printer.</summary>
    [JsonPropertyName("host")]
    public string? Host { get; set; }

}
