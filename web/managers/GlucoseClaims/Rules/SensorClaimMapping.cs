using web.Data.Models;
using web.Repositories.GlucoseClaimProfiles.Dtos;
using web.Repositories.GlucoseClaims.Dtos;
using web.Services.ClaimForm;
using web.Services.ClaimForm.Dtos.Fill;
using web.Services.ClaimForm.Dtos.Send;

namespace web.Managers.GlucoseClaims.Rules;

/// <summary>A claim and the member's details for a claim to the claim form's request, and the form's problems to the claim's. Pure functions.</summary>
public static class SensorClaimMapping
{
    /// <summary>
    /// What the claim form needs: the member's details (cleaned and ready, <c>ClaimProfileRules.IsReady</c>) and the claim (saved, so
    /// the required fields are there). Only the fault's own answers are set.
    /// </summary>
    public static FillRequestDto ToFillRequest(GlucoseClaimProfileDto profile, GlucoseClaimDetailsDto details) => new()
    {
        PumpUserName = profile.PumpUserName ?? string.Empty,
        Guardian = profile.Guardian,
        Email = profile.Email ?? string.Empty,
        Phone = profile.Phone ?? string.Empty,
        Address = profile.Address ?? string.Empty,
        PostalCode = profile.PostalCode ?? string.Empty,
        City = profile.City ?? string.Empty,
        PumpSerialNumber = profile.PumpSerialNumber ?? string.Empty,
        Clinic = profile.Clinic ?? string.Empty,
        Lot = details.Lot ?? string.Empty,
        ExpiresOn = details.ExpiresOn ?? throw Missing(nameof(details.ExpiresOn)),
        InsertedOn = details.InsertedOn ?? throw Missing(nameof(details.InsertedOn)),
        FailedOn = details.FailedOn ?? throw Missing(nameof(details.FailedOn)),
        Placement = details.Placement ?? string.Empty,
        Issue = ToIssue(details.Issue ?? throw Missing(nameof(details.Issue))),
        UsedOverpatch = details.UsedOverpatch,
        CleanedSite = details.CleanedSite,
        PumpErrorMessage = details.PumpErrorMessage,
        MissingValuesFor = details.MissingValuesFor,
        Error11Moment = details.Error11Moment switch
        {
            SensorClaimMoment.WarmUp => Error11Moment.WarmUp,
            SensorClaimMoment.MidSession => Error11Moment.MidSession,
            _ => null,
        },
        Calibrated = details.Calibrated,
        WrongValues = details.WrongValues,
        Description = details.Description,
    };

    public static SensorIssue ToIssue(SensorClaimIssue issue) => issue switch
    {
        SensorClaimIssue.StuckInApplicator => SensorIssue.StuckInApplicator,
        SensorClaimIssue.AdhesiveLoosened => SensorIssue.AdhesiveLoosened,
        SensorClaimIssue.StoppedShowingValues => SensorIssue.StoppedShowingValues,
        SensorClaimIssue.SensorError11 => SensorIssue.SensorError11,
        SensorClaimIssue.WrongValues => SensorIssue.WrongValues,
        SensorClaimIssue.CouldNotPair => SensorIssue.CouldNotPair,
        SensorClaimIssue.Other => SensorIssue.Other,
        _ => throw new ArgumentOutOfRangeException(nameof(issue), issue, null),
    };

    public static GlucoseClaimProblem ToProblem(ClaimFormProblem problem) => problem switch
    {
        ClaimFormProblem.NotConfigured => GlucoseClaimProblem.NotConfigured,
        ClaimFormProblem.BrowserMissing => GlucoseClaimProblem.BrowserMissing,
        ClaimFormProblem.Unreachable => GlucoseClaimProblem.Unreachable,
        ClaimFormProblem.Timeout => GlucoseClaimProblem.Timeout,
        ClaimFormProblem.FormChanged => GlucoseClaimProblem.FormChanged,
        ClaimFormProblem.Rejected => GlucoseClaimProblem.Rejected,
        ClaimFormProblem.Outdated => GlucoseClaimProblem.Outdated,
        ClaimFormProblem.TestMode => GlucoseClaimProblem.TestMode,
        _ => GlucoseClaimProblem.Unexpected,
    };

    /// <summary>The fields the form would send, for the claim.</summary>
    public static IReadOnlyList<GlucoseClaimFieldDto> ToFields(FillResponseDto response) =>
        [.. response.Fields.Select(x => new GlucoseClaimFieldDto(x.Label, x.Value))];

    /// <summary>The fields the form was filled with, the only ones that may be sent.</summary>
    public static IReadOnlyList<FilledFieldDto> ToApproved(GlucoseClaimStateDto state) =>
        [.. state.FilledFields.Select(x => new FilledFieldDto { Label = x.Label, Value = x.Value })];

    /// <summary>The claim's state after the form answered (or did not): sent or perhaps sent, with what the answer said.</summary>
    public static GlucoseClaimStateDto ToState(SendResponseDto response, GlucoseClaimStateDto sending, DateTimeOffset now) => new()
    {
        Status = response.Outcome == SendOutcome.Sent ? GlucoseClaimStatus.Sent : GlucoseClaimStatus.SendUnconfirmed,
        FilledAt = sending.FilledAt,
        FilledFields = sending.FilledFields,
        SentAt = now,
        ReceiptReference = Shorten(response.Reference, GlucoseClaim.MaxReceiptReferenceLength),
        ReceiptRequestId = Shorten(response.RequestId, GlucoseClaim.MaxReceiptReferenceLength),
        ReceiptText = Shorten(response.ReceiptText, GlucoseClaim.MaxReceiptTextLength),
        ReceiptResponse = Shorten(response.ResponseBody, GlucoseClaim.MaxReceiptTextLength),
    };

    /// <summary>Trimmed and at most <paramref name="max"/> characters, or null when there is nothing.</summary>
    public static string? Shorten(string? text, int max)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed.Length > max ? trimmed[..max] : trimmed;
    }

    private static ArgumentException Missing(string field) => new($"A saved claim has {field}.", "details");
}
