using System.Text.Json;
using web.Data.Models;
using web.Repositories.GlucoseClaims.Dtos;

namespace web.Repositories.GlucoseClaims.Mappers;

// In memory only: the fields the form would send are JSON, which EF cannot read in a projection.
public static class GlucoseClaimMapper
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static GlucoseClaimDto ToDto(this GlucoseClaim entity) => new()
    {
        Id = entity.Id,
        MemberId = entity.MemberId,
        ChangeId = entity.ChangeId,
        CreatedAt = Utc(entity.CreatedAt),
        Details = new GlucoseClaimDetailsDto
        {
            Reference = entity.Reference,
            Lot = entity.Lot,
            ManufacturedOn = entity.ManufacturedOn,
            ExpiresOn = entity.ExpiresOn,
            InsertedOn = entity.InsertedOn,
            FailedOn = entity.FailedOn,
            Placement = entity.Placement,
            Issue = entity.Issue,
            UsedOverpatch = entity.UsedOverpatch,
            CleanedSite = entity.CleanedSite,
            PumpErrorMessage = entity.PumpErrorMessage,
            MissingValuesFor = entity.MissingValuesFor,
            Error11Moment = entity.Error11Moment,
            Calibrated = entity.Calibrated,
            WrongValues = entity.WrongValues,
            Description = entity.Description,
        },
        State = new GlucoseClaimStateDto
        {
            Status = entity.Status,
            SendWhenFilled = entity.SendWhenFilled,
            Problem = entity.Problem,
            ProblemMessage = entity.ProblemMessage,
            Attempts = entity.Attempts,
            NextAttemptAt = entity.NextAttemptAt is { } next ? Utc(next) : null,
            FilledAt = entity.FilledAt is { } filled ? Utc(filled) : null,
            FilledFields = ReadFields(entity.FilledFieldsJson),
            SentAt = entity.SentAt is { } sent ? Utc(sent) : null,
            ReceiptReference = entity.ReceiptReference,
            ReceiptRequestId = entity.ReceiptRequestId,
            ReceiptText = entity.ReceiptText,
            ReceiptResponse = entity.ReceiptResponse,
        },
    };

    public static GlucoseClaim ToEntity(this GlucoseClaimDto dto)
    {
        var entity = new GlucoseClaim { Id = dto.Id, MemberId = dto.MemberId, ChangeId = dto.ChangeId };
        dto.Details.ApplyTo(entity);
        dto.State.ApplyTo(entity);
        return entity;
    }

    /// <summary>What the family filled in. Throws <see cref="ArgumentException"/> when a required field is missing.</summary>
    public static void ApplyTo(this GlucoseClaimDetailsDto details, GlucoseClaim entity)
    {
        entity.Reference = Text(details.Reference);
        entity.Lot = Text(details.Lot) ?? throw Missing(nameof(details.Lot));
        entity.ManufacturedOn = details.ManufacturedOn;
        entity.ExpiresOn = details.ExpiresOn ?? throw Missing(nameof(details.ExpiresOn));
        entity.InsertedOn = details.InsertedOn ?? throw Missing(nameof(details.InsertedOn));
        entity.FailedOn = details.FailedOn ?? throw Missing(nameof(details.FailedOn));
        entity.Placement = Text(details.Placement) ?? throw Missing(nameof(details.Placement));
        entity.Issue = details.Issue ?? throw Missing(nameof(details.Issue));
        entity.UsedOverpatch = details.UsedOverpatch;
        entity.CleanedSite = details.CleanedSite;
        entity.PumpErrorMessage = Text(details.PumpErrorMessage);
        entity.MissingValuesFor = Text(details.MissingValuesFor);
        entity.Error11Moment = details.Error11Moment;
        entity.Calibrated = details.Calibrated;
        entity.WrongValues = Text(details.WrongValues);
        entity.Description = Text(details.Description);
    }

    public static void ApplyTo(this GlucoseClaimStateDto state, GlucoseClaim entity)
    {
        entity.Status = state.Status;
        entity.SendWhenFilled = state.SendWhenFilled;
        entity.Problem = state.Problem;
        entity.ProblemMessage = Text(state.ProblemMessage);
        entity.Attempts = state.Attempts;
        entity.NextAttemptAt = state.NextAttemptAt?.UtcDateTime;
        entity.FilledAt = state.FilledAt?.UtcDateTime;
        entity.FilledFieldsJson = state.FilledFields.Count == 0 ? null : JsonSerializer.Serialize(state.FilledFields, JsonOptions);
        entity.SentAt = state.SentAt?.UtcDateTime;
        entity.ReceiptReference = Text(state.ReceiptReference);
        entity.ReceiptRequestId = Text(state.ReceiptRequestId);
        entity.ReceiptText = Text(state.ReceiptText);
        entity.ReceiptResponse = Text(state.ReceiptResponse);
    }

    /// <summary>The fields the form would send, or none when there are none or the JSON cannot be read.</summary>
    public static IReadOnlyList<GlucoseClaimFieldDto> ReadFields(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<GlucoseClaimFieldDto>>(json, JsonOptions)?
                .Where(x => x is not null && !string.IsNullOrEmpty(x.Label)).ToList() ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static DateTimeOffset Utc(DateTime value) => new(DateTime.SpecifyKind(value, DateTimeKind.Utc), TimeSpan.Zero);

    private static string? Text(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    private static ArgumentException Missing(string field) => new($"A claim needs {field}.", "details");
}
