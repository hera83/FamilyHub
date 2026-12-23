using web.Data.Models;
using web.Repositories.GlucoseClaimProfiles.Dtos;
using web.Repositories.GlucoseClaims.Dtos;
using web.Services.ClaimForm;
using web.Services.ClaimForm.Dtos.Fill;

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
        _ => GlucoseClaimProblem.Unexpected,
    };

    /// <summary>The fields the form would send, for the claim.</summary>
    public static IReadOnlyList<GlucoseClaimFieldDto> ToFields(FillResponseDto response) =>
        [.. response.Fields.Select(x => new GlucoseClaimFieldDto(x.Label, x.Value))];

    private static ArgumentException Missing(string field) => new($"A saved claim has {field}.", "details");
}
