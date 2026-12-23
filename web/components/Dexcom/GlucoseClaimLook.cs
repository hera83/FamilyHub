using web.Components.Ui;
using web.Extensions;
using web.Managers.GlucoseClaims.Dtos;
using web.Managers.GlucoseClaims.Rules;
using web.Repositories.GlucoseClaims.Dtos;

namespace web.Components.Dexcom;

/// <summary>How a claim is shown on Dexcom-indstillinger and in its dialogs. Pure functions – unit-tested.</summary>
public static class GlucoseClaimLook
{
    /// <summary>The day in the household's time zone.</summary>
    public static DateOnly LocalDay(DateTimeOffset time, TimeZoneInfo timeZone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time, timeZone).DateTime);

    /// <summary>"12. okt. 2027": a date on a box, which is often next year.</summary>
    public static string BoxDate(DateOnly date) => date.ToString("d. MMM yyyy", DanishFormatHelper.Culture);

    /// <summary>The claim's line in the list: "Fejlede 12. dec. · Sensorens klister løsnede sig fra huden før tid".</summary>
    public static string Title(GlucoseClaimDto claim) =>
        string.Join(" · ", new[]
        {
            claim.Details.FailedOn is { } failed ? $"Fejlede {DanishFormatHelper.DayMonth(failed)}" : null,
            claim.Details.Issue?.Label,
        }.OfType<string>());

    /// <summary>The sensor the claim is over: "LOT 1234567 · Holdbarhed 1. mar. 2027 · Sat i 2. dec.".</summary>
    public static string SensorText(GlucoseClaimDetailsDto details) =>
        string.Join(" · ", new[]
        {
            details.Lot is { } lot ? $"LOT {lot}" : null,
            details.ExpiresOn is { } expires ? $"Holdbarhed {BoxDate(expires)}" : null,
            details.InsertedOn is { } inserted ? $"Sat i {DanishFormatHelper.DayMonth(inserted)}" : null,
        }.OfType<string>());

    /// <summary>The status badge's colour: filled is green, a failure red, waiting or a retry yellow, the queue neutral.</summary>
    public static HubTone Tone(SensorClaimProgress progress) => progress switch
    {
        SensorClaimProgress.Filled => HubTone.Success,
        SensorClaimProgress.Failed => HubTone.Danger,
        SensorClaimProgress.WaitingForDetails or SensorClaimProgress.Retrying => HubTone.Warning,
        SensorClaimProgress.Filling => HubTone.Info,
        _ => HubTone.Neutral,
    };

    /// <summary>The status badge's icon, so the colour never stands alone.</summary>
    public static IconName Icon(SensorClaimProgress progress) => progress switch
    {
        SensorClaimProgress.Filled => IconName.CheckCircle,
        SensorClaimProgress.Failed => IconName.XCircle,
        SensorClaimProgress.WaitingForDetails => IconName.AlertTriangle,
        SensorClaimProgress.Retrying => IconName.Refresh,
        _ => IconName.Clock,
    };

    /// <summary>"Prøv igen" is offered for a claim that failed or waits for a retry.</summary>
    public static bool CanRetry(SensorClaimProgress progress) => progress is SensorClaimProgress.Failed or SensorClaimProgress.Retrying;
}
