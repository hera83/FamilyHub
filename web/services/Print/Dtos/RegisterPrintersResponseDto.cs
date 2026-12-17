using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Print.Dtos;

/// <summary>A registered printer: its name and settings, and everything read from the printer itself (IPP and mDNS).</summary>
public sealed class RegisterPrintersResponseDto
{
    /// <summary>The printer's id (GUID). Use it to print on the printer.</summary>
    [JsonPropertyName("id")]
    public Guid? Id { get; set; }

    /// <summary>Display name, chosen at registration or the printer's own name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>Free-text note, if any.</summary>
    [JsonPropertyName("note")]
    public string? Note { get; set; }

    /// <summary>False means the printer is deactivated, and nothing is printed on it until it's activated again.</summary>
    [JsonPropertyName("isActive")]
    public bool? IsActive { get; set; }

    /// <summary>Host (IP address or hostname) the API uses to reach the printer.</summary>
    [JsonPropertyName("host")]
    public string? Host { get; set; }

    /// <summary>The printer's IP address, if known.</summary>
    [JsonPropertyName("ipAddress")]
    public string? IpAddress { get; set; }

    /// <summary>The printer's own mDNS hostname, e.g. HPA1B2C3.local.</summary>
    [JsonPropertyName("mdnsHostName")]
    public string? MdnsHostName { get; set; }

    /// <summary>IPP port, normally 631.</summary>
    [JsonPropertyName("port")]
    public int? Port { get; set; }

    /// <summary>IPP resource path, e.g. ipp/print.</summary>
    [JsonPropertyName("resourcePath")]
    public string? ResourcePath { get; set; }

    /// <summary>Full IPP URI, e.g. ipp://192.168.1.20:631/ipp/print.</summary>
    [JsonPropertyName("printerUri")]
    public string? PrinterUri { get; set; }

    /// <summary>The name the printer reports about itself.</summary>
    [JsonPropertyName("printerName")]
    public string? PrinterName { get; set; }

    /// <summary>Manufacturer, e.g. HP.</summary>
    [JsonPropertyName("manufacturer")]
    public string? Manufacturer { get; set; }

    /// <summary>Model name.</summary>
    [JsonPropertyName("model")]
    public string? Model { get; set; }

    /// <summary>Manufacturer and model as the printer reports them, e.g. HP OfficeJet Pro 9010 series.</summary>
    [JsonPropertyName("makeAndModel")]
    public string? MakeAndModel { get; set; }

    /// <summary>Serial number.</summary>
    [JsonPropertyName("serialNumber")]
    public string? SerialNumber { get; set; }

    /// <summary>The printer's UUID, which identifies it even if its address changes.</summary>
    [JsonPropertyName("uuid")]
    public string? Uuid { get; set; }

    /// <summary>IEEE 1284 device ID string (MFG/MDL/CMD/...).</summary>
    [JsonPropertyName("deviceId")]
    public string? DeviceId { get; set; }

    /// <summary>Firmware version.</summary>
    [JsonPropertyName("firmwareVersion")]
    public string? FirmwareVersion { get; set; }

    /// <summary>Location as configured on the printer.</summary>
    [JsonPropertyName("location")]
    public string? Location { get; set; }

    /// <summary>Description as configured on the printer.</summary>
    [JsonPropertyName("info")]
    public string? Info { get; set; }

    /// <summary>The printer's embedded web server (admin page).</summary>
    [JsonPropertyName("adminUrl")]
    public string? AdminUrl { get; set; }

    /// <summary>idle, processing or stopped when the printer was last read.</summary>
    [JsonPropertyName("state")]
    public string? State { get; set; }

    /// <summary>IPP printer-state-reasons when the printer was last read, e.g. media-empty or toner-low.</summary>
    [JsonPropertyName("stateReasons")]
    public List<string>? StateReasons { get; set; }

    /// <summary>The printer's own state message, if any.</summary>
    [JsonPropertyName("stateMessage")]
    public string? StateMessage { get; set; }

    /// <summary>Whether the printer can print in color. Null when it doesn't say.</summary>
    [JsonPropertyName("supportsColor")]
    public bool? SupportsColor { get; set; }

    /// <summary>Whether the printer can print two-sided. Null when it doesn't say.</summary>
    [JsonPropertyName("supportsDuplex")]
    public bool? SupportsDuplex { get; set; }

    /// <summary>MIME types the printer accepts, e.g. application/pdf or image/pwg-raster.</summary>
    [JsonPropertyName("documentFormats")]
    public List<string>? DocumentFormats { get; set; }

    /// <summary>Paper sizes the printer supports (IPP media names, e.g. iso_a4_210x297mm).</summary>
    [JsonPropertyName("mediaSupported")]
    public List<string>? MediaSupported { get; set; }

    /// <summary>The printer's default paper size.</summary>
    [JsonPropertyName("mediaDefault")]
    public string? MediaDefault { get; set; }

    /// <summary>Print resolutions the printer supports, e.g. 600x600dpi.</summary>
    [JsonPropertyName("resolutions")]
    public List<string>? Resolutions { get; set; }

    /// <summary>IPP versions the printer supports.</summary>
    [JsonPropertyName("ippVersions")]
    public List<string>? IppVersions { get; set; }

    /// <summary>Ink, toner and drum levels when the printer was last read.</summary>
    [JsonPropertyName("supplies")]
    public List<PrinterSupplyDto>? Supplies { get; set; }

    /// <summary>DNS-SD service types the printer advertised, e.g. _ipp._tcp.local.</summary>
    [JsonPropertyName("mdnsServices")]
    public List<string>? MdnsServices { get; set; }

    /// <summary>Whether the printer identifies itself as an HP printer.</summary>
    [JsonPropertyName("isHp")]
    public bool? IsHp { get; set; }

    /// <summary>Every attribute from IPP Get-Printer-Attributes, values rendered as strings.</summary>
    [JsonPropertyName("ippAttributes")]
    public Dictionary<string, List<string>>? IppAttributes { get; set; }

    /// <summary>Every mDNS TXT record key and value the printer advertised.</summary>
    [JsonPropertyName("mdnsTxtRecords")]
    public Dictionary<string, string>? MdnsTxtRecords { get; set; }

    /// <summary>When the printer was last read (UTC, ISO 8601).</summary>
    [JsonPropertyName("infoRetrievedAt")]
    public DateTimeOffset? InfoRetrievedAt { get; set; }

    /// <summary>When the printer was registered (UTC, ISO 8601).</summary>
    [JsonPropertyName("createdAt")]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>When the printer was last changed or read (UTC, ISO 8601).</summary>
    [JsonPropertyName("updatedAt")]
    public DateTimeOffset? UpdatedAt { get; set; }

}
