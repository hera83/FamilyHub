using web.Data.Models;
using web.Managers.GlucoseClaims.Dtos;
using web.Managers.GlucoseDevices.Rules;
using web.Repositories.GlucoseClaims.Dtos;
using web.Repositories.GlucoseDevices.Dtos;

namespace web.Managers.GlucoseClaims.Rules;

/// <summary>
/// A claim over a sensor that did not last its days, as the claim form asks for it: when "Skiftet" offers a claim, the faults with
/// the form's texts and the questions each one has (the form's own conditions), the placement's suggestions, how a claim is cleaned
/// and checked, and the Danish texts for where a claim is. Pure functions, unit-tested.
/// </summary>
public static class SensorClaimRules
{
    /// <summary>"Skiftet" offers a claim when more than this is left before the sensor is due.</summary>
    public static readonly TimeSpan ClaimWindow = TimeSpan.FromHours(12);

    public const int MinLotLength = 7;

    public const int MaxLotLength = GlucoseClaim.MaxLotLength;

    public const int MaxTextLength = GlucoseClaim.MaxTextLength;

    public const int MaxDescriptionLength = GlucoseClaim.MaxDescriptionLength;

    /// <summary>The form says a claim must be made at the latest 3 months after the sensor failed.</summary>
    public const int ClaimMonths = 3;

    /// <summary>How many times in a row the form may be unreachable (or too slow, or the browser missing) before the claim fails.</summary>
    public const int MaxAttempts = 5;

    /// <summary>How long to wait before the form is tried again after it could not be reached.</summary>
    public static readonly TimeSpan RetryAfter = TimeSpan.FromMinutes(30);

    /// <summary>The placement's suggestions under the field. Anything else can be written.</summary>
    public static IReadOnlyList<string> PlacementSuggestions { get; } =
        ["Arm venstre side", "Arm højre side", "Mave venstre side", "Mave højre side"];

    /// <summary>The faults in the form's order.</summary>
    public static IReadOnlyList<SensorClaimIssue> Issues { get; } = Enum.GetValues<SensorClaimIssue>();

    /// <summary>
    /// What Family Hub knows of the sensor from "Skiftet" (step 90): "Reklamér" does not ask for it again, only for what is missing or wrong
    /// there (<see cref="SensorErrors"/>), in this order.
    /// </summary>
    public static IReadOnlyList<SensorClaimField> SensorFields { get; } =
        [SensorClaimField.Lot, SensorClaimField.ExpiresOn, SensorClaimField.InsertedOn];

    public const string PlacementError = "Skriv, hvor sensoren sad.";
    public const string IssueError = "Vælg, hvad der var galt med sensoren.";
    public const string YesNoError = "Vælg ja eller nej.";
    public const string MomentError = "Vælg, hvornår fejlen kom.";
    public const string AnswerError = "Skriv et svar.";
    public const string LotMissingError = "Skriv LOT fra æsken.";
    public const string LotError = "LOT skal have 7-10 cifre.";
    public const string ExpiresOnError = "Vælg holdbarheden fra æsken.";
    public const string InsertedOnError = "Vælg, hvornår sensoren blev sat i.";
    public const string InsertedInFutureError = "Sensoren kan ikke være sat i efter i dag.";
    public const string FailedOnError = "Vælg, hvornår sensoren fejlede.";
    public const string FailedInFutureError = "Datoen kan ikke være efter i dag.";
    public const string FailedBeforeInsertedError = "Sensoren kan ikke have fejlet, før den blev sat i.";
    public const string TooLateError = "Der skal reklameres senest 3 måneder efter, at sensoren fejlede.";

    /// <summary>
    /// "Skiftet" offers a claim: the device is a sensor with a registered change and more than 12 hours left. A sensor that is
    /// nearly due has lasted its days.
    /// </summary>
    public static bool CanClaim(GlucoseDeviceDto? device, DateTimeOffset now) =>
        device is { Kind: GlucoseDeviceKind.Sensor } && device.TimeLeft(now) is { } left && left > ClaimWindow;

    extension(SensorClaimIssue issue)
    {
        /// <summary>The form's text without »(G7)«: "Sensorens klister løsnede sig fra huden før tid".</summary>
        public string Label => issue switch
        {
            SensorClaimIssue.StuckInApplicator => "Sensoren sad fast i applikatoren",
            SensorClaimIssue.AdhesiveLoosened => "Sensorens klister løsnede sig fra huden før tid",
            SensorClaimIssue.StoppedShowingValues => "Sensoren stoppede med at vise værdier",
            SensorClaimIssue.SensorError11 => "Sensorfejl 11",
            SensorClaimIssue.WrongValues => "Sensoren viste fejlagtige glukoseværdier",
            SensorClaimIssue.CouldNotPair => "Det var ikke muligt at parre sensoren",
            _ => "Anden fejl",
        };

        /// <summary>The questions the form shows for the fault, in the form's order (its own conditions). None for two of them.</summary>
        public IReadOnlyList<SensorClaimField> Questions => issue switch
        {
            SensorClaimIssue.AdhesiveLoosened => [SensorClaimField.UsedOverpatch, SensorClaimField.CleanedSite],
            SensorClaimIssue.StoppedShowingValues =>
                [SensorClaimField.PumpErrorMessage, SensorClaimField.CleanedSite, SensorClaimField.MissingValuesFor],
            SensorClaimIssue.SensorError11 => [SensorClaimField.Error11Moment, SensorClaimField.CleanedSite],
            SensorClaimIssue.WrongValues => [SensorClaimField.Calibrated, SensorClaimField.WrongValues, SensorClaimField.CleanedSite],
            SensorClaimIssue.Other => [SensorClaimField.Description],
            _ => [],
        };
    }

    extension(SensorClaimField claimField)
    {
        /// <summary>The field's name as on the form.</summary>
        public string Label => claimField switch
        {
            SensorClaimField.Placement => "Placering",
            SensorClaimField.Issue => "Hvilken fejl oplevede du med G7 sensoren?",
            SensorClaimField.UsedOverpatch => "Brugte du Dexcom Overpatch?",
            SensorClaimField.PumpErrorMessage => "Hvilken fejlmeddelelse fik du i din Tandem insulinpumpe?",
            SensorClaimField.Error11Moment => "Hvornår fik du sensorfejl 11?",
            SensorClaimField.Calibrated => "Har du forsøgt at kalibrere sensoren?",
            SensorClaimField.WrongValues => "Eksempler på misvisende værdier (CGM + BG)",
            SensorClaimField.CleanedSite => "Rengjorde du indstiksstedet med en spritsserviet?",
            SensorClaimField.MissingValuesFor => "Hvor lang tid manglede sensorværdier, før du fjernede sensoren?",
            SensorClaimField.Description => "Beskrivelse",
            SensorClaimField.Lot => "LOT",
            SensorClaimField.ExpiresOn => "Holdbarhed",
            SensorClaimField.InsertedOn => "Isætningsdato",
            _ => "Datoen hvor sensoren fejlede",
        };

        /// <summary>How the question is answered. Only the fault's questions have one that matters.</summary>
        public SensorClaimAnswerKind AnswerKind => claimField switch
        {
            SensorClaimField.UsedOverpatch or SensorClaimField.Calibrated or SensorClaimField.CleanedSite => SensorClaimAnswerKind.YesNo,
            SensorClaimField.Error11Moment => SensorClaimAnswerKind.Moment,
            SensorClaimField.Description => SensorClaimAnswerKind.LongText,
            _ => SensorClaimAnswerKind.Text,
        };

        /// <summary>How long a text answer may be.</summary>
        public int MaxLength => claimField switch
        {
            SensorClaimField.Description => MaxDescriptionLength,
            SensorClaimField.Lot => MaxLotLength,
            _ => MaxTextLength,
        };
    }

    extension(SensorClaimMoment moment)
    {
        /// <summary>The form's text: "Under sensorens opvarmningsperiode".</summary>
        public string Label => moment == SensorClaimMoment.WarmUp
            ? "Under sensorens opvarmningsperiode"
            : "Midt i igangværende sensorsession";
    }

    /// <summary>The text of a fault's question in the details ("Ja", "Nej", the moment's text or the text), or null when not answered.</summary>
    public static string? AnswerText(this GlucoseClaimDetailsDto details, SensorClaimField field) => field switch
    {
        SensorClaimField.UsedOverpatch => YesNo(details.UsedOverpatch),
        SensorClaimField.CleanedSite => YesNo(details.CleanedSite),
        SensorClaimField.Calibrated => YesNo(details.Calibrated),
        SensorClaimField.Error11Moment => details.Error11Moment?.Label,
        SensorClaimField.PumpErrorMessage => details.PumpErrorMessage,
        SensorClaimField.MissingValuesFor => details.MissingValuesFor,
        SensorClaimField.WrongValues => details.WrongValues,
        SensorClaimField.Description => details.Description,
        SensorClaimField.Placement => details.Placement,
        SensorClaimField.Issue => details.Issue?.Label,
        SensorClaimField.Lot => details.Lot,
        _ => null,
    };

    /// <summary>
    /// A new claim's details from what is known about the sensor in use: what the box said at the change, the day it was put in
    /// (the change's day in the household's time zone) and today as the day it failed. LOT is written as the digits from the box.
    /// </summary>
    public static GlucoseClaimDetailsDto Prepare(DeviceProductDto? product, DateTimeOffset? insertedAt, DateOnly today, TimeZoneInfo timeZone) => new()
    {
        Reference = product?.Reference,
        Lot = product?.Lot?.ToString(System.Globalization.CultureInfo.InvariantCulture),
        ManufacturedOn = product?.ManufacturedOn,
        ExpiresOn = product?.ExpiresOn,
        InsertedOn = insertedAt is { } at ? DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, timeZone).DateTime) : null,
        FailedOn = today,
    };

    /// <summary>
    /// The details cleaned before they are checked and saved: text trimmed with one space between words (null when empty), LOT
    /// without spaces, and only the answers to the fault's own questions (the others are cleared, as the form hides them).
    /// </summary>
    public static GlucoseClaimDetailsDto Clean(GlucoseClaimDetailsDto details)
    {
        var questions = details.Issue?.Questions ?? [];
        bool Asks(SensorClaimField field) => questions.Contains(field);
        return details with
        {
            Reference = CleanText(details.Reference)?.ToUpperInvariant(),
            Lot = details.Lot is null ? null : NullIfEmpty(string.Concat(details.Lot.Where(c => !char.IsWhiteSpace(c)))),
            Placement = CleanText(details.Placement),
            UsedOverpatch = Asks(SensorClaimField.UsedOverpatch) ? details.UsedOverpatch : null,
            CleanedSite = Asks(SensorClaimField.CleanedSite) ? details.CleanedSite : null,
            PumpErrorMessage = Asks(SensorClaimField.PumpErrorMessage) ? CleanText(details.PumpErrorMessage) : null,
            MissingValuesFor = Asks(SensorClaimField.MissingValuesFor) ? CleanText(details.MissingValuesFor) : null,
            Error11Moment = Asks(SensorClaimField.Error11Moment) ? details.Error11Moment : null,
            Calibrated = Asks(SensorClaimField.Calibrated) ? details.Calibrated : null,
            WrongValues = Asks(SensorClaimField.WrongValues) ? CleanText(details.WrongValues) : null,
            Description = Asks(SensorClaimField.Description) ? CleanText(details.Description) : null,
        };
    }

    /// <summary>
    /// The errors to show under the fields, in the order "Reklamér" shows them, for the details cleaned (<see cref="Clean"/>). Empty when
    /// the claim can be saved. <paramref name="today"/> is the household's day: a date after it is wrong, and the form takes claims
    /// up to 3 months after the sensor failed.
    /// </summary>
    public static IReadOnlyDictionary<SensorClaimField, string> Errors(GlucoseClaimDetailsDto details, DateOnly today)
    {
        var cleaned = Clean(details);
        var errors = new Dictionary<SensorClaimField, string>();
        void Add(SensorClaimField field, string? error)
        {
            if (error is not null)
            {
                errors[field] = error;
            }
        }

        Add(SensorClaimField.Placement, cleaned.Placement switch
        {
            null => PlacementError,
            { Length: > MaxTextLength } => TooLong(MaxTextLength),
            _ => null,
        });
        Add(SensorClaimField.Issue, cleaned.Issue is null ? IssueError : null);
        foreach (var question in cleaned.Issue?.Questions ?? [])
        {
            Add(question, QuestionError(cleaned, question));
        }

        Add(SensorClaimField.Lot, cleaned.Lot switch
        {
            null => LotMissingError,
            { } lot when lot.Length is < MinLotLength or > MaxLotLength || !lot.All(char.IsAsciiDigit) => LotError,
            _ => null,
        });
        Add(SensorClaimField.ExpiresOn, cleaned.ExpiresOn is null ? ExpiresOnError : null);
        Add(SensorClaimField.InsertedOn, cleaned.InsertedOn switch
        {
            null => InsertedOnError,
            { } inserted when inserted > today => InsertedInFutureError,
            _ => null,
        });
        Add(SensorClaimField.FailedOn, cleaned.FailedOn switch
        {
            null => FailedOnError,
            { } failed when failed > today => FailedInFutureError,
            { } failed when cleaned.InsertedOn is { } inserted && failed < inserted => FailedBeforeInsertedError,
            { } failed when failed < today.AddMonths(-ClaimMonths) => TooLateError,
            _ => null,
        });
        return errors;
    }

    /// <summary>The errors in <see cref="SensorFields"/>. Empty when Family Hub knows all the claim needs about the sensor.</summary>
    public static IReadOnlyDictionary<SensorClaimField, string> SensorErrors(GlucoseClaimDetailsDto details, DateOnly today) =>
        Errors(details, today).Where(x => SensorFields.Contains(x.Key)).ToDictionary();

    /// <summary>No field has an error (<see cref="Errors"/>).</summary>
    public static bool IsValid(GlucoseClaimDetailsDto details, DateOnly today) => Errors(details, today).Count == 0;

    /// <summary>The claim is sent, may be sent or is on its way: its answers are what Rubin Medical has, so they cannot be changed.</summary>
    public static bool IsSentOrOnItsWay(GlucoseClaimStatus status) =>
        status is GlucoseClaimStatus.SendQueued or GlucoseClaimStatus.Sending or GlucoseClaimStatus.Sent or GlucoseClaimStatus.SendUnconfirmed;

    /// <summary>The form is filled with the claim's answers: it has what the form would send (or sent) and the filled form as a PDF.</summary>
    public static bool IsFilledIn(GlucoseClaimStatus status) => status == GlucoseClaimStatus.Filled || IsSentOrOnItsWay(status);

    /// <summary>The family has said yes, and nothing more is needed from them: it is sent by itself when the form is filled, or it is being sent.</summary>
    public static bool WillBeSent(this GlucoseClaimStateDto state) =>
        state.SendWhenFilled || state.Status is GlucoseClaimStatus.SendQueued or GlucoseClaimStatus.Sending;

    /// <summary>Where the claim is, as the family sees it. A claim in the queue waits while the member's details are not ready.</summary>
    public static SensorClaimProgress Progress(this GlucoseClaimDto claim, bool profileReady, DateTimeOffset now) => claim.State.Status switch
    {
        GlucoseClaimStatus.Filling => SensorClaimProgress.Filling,
        GlucoseClaimStatus.Filled when claim.State.Problem == GlucoseClaimProblem.TestMode => SensorClaimProgress.Tested,
        GlucoseClaimStatus.Filled when claim.State.Problem is not (null or GlucoseClaimProblem.Outdated) => SensorClaimProgress.NotSent,
        GlucoseClaimStatus.Filled => SensorClaimProgress.Filled,
        GlucoseClaimStatus.Failed => SensorClaimProgress.Failed,
        GlucoseClaimStatus.SendQueued => SensorClaimProgress.SendQueued,
        GlucoseClaimStatus.Sending => SensorClaimProgress.Sending,
        GlucoseClaimStatus.Sent => SensorClaimProgress.Sent,
        GlucoseClaimStatus.SendUnconfirmed => SensorClaimProgress.SendUnconfirmed,
        _ when !profileReady => SensorClaimProgress.WaitingForDetails,
        _ when claim.State.NextAttemptAt is { } next && next > now => SensorClaimProgress.Retrying,
        _ => SensorClaimProgress.Queued,
    };

    /// <summary>
    /// "Venter på oplysningerne til reklamation", "Udfyldes snart", "Prøver igen i dag kl. 14:30", "Udfyldes nu", "Udfyldt, ikke sendt",
    /// "Kunne ikke udfyldes", "Sendes snart", "Sendes nu", "Sendt i dag kl. 14:30", "Blev ikke sendt", "Testet, ikke sendt" or "Måske sendt i dag kl.
    /// 14:30". In the household's time zone.
    /// </summary>
    public static string StatusText(this GlucoseClaimDto claim, bool profileReady, DateTimeOffset now, TimeZoneInfo timeZone) =>
        claim.Progress(profileReady, now) switch
        {
            SensorClaimProgress.WaitingForDetails => "Venter på oplysningerne til reklamation",
            SensorClaimProgress.Retrying => "Prøver igen " + GlucoseDeviceRules.When(claim.State.NextAttemptAt!.Value, now, timeZone),
            SensorClaimProgress.Filling => "Udfyldes nu",
            SensorClaimProgress.Filled => "Udfyldt, ikke sendt",
            SensorClaimProgress.Failed => "Kunne ikke udfyldes",
            SensorClaimProgress.NotSent => "Blev ikke sendt",
            SensorClaimProgress.Tested => "Testet, ikke sendt",
            SensorClaimProgress.SendQueued => "Sendes snart",
            SensorClaimProgress.Sending => "Sendes nu",
            SensorClaimProgress.Sent => "Sendt" + SentWhen(claim.State, now, timeZone),
            SensorClaimProgress.SendUnconfirmed => "Måske sendt" + SentWhen(claim.State, now, timeZone),
            _ => "Udfyldes snart",
        };

    /// <summary>Why the last try failed, in Danish for the family, or null. A refused value names the field (the form's own words).</summary>
    public static string? ProblemText(this GlucoseClaimStateDto state) => state.Problem switch
    {
        null => null,
        GlucoseClaimProblem.NotConfigured => "Reklamationsblanketten er ikke sat op.",
        GlucoseClaimProblem.BrowserMissing => "Browseren, der udfylder blanketten, mangler på serveren.",
        GlucoseClaimProblem.Unreachable => "Blanketten kunne ikke nås.",
        GlucoseClaimProblem.Timeout => "Blanketten svarede ikke i tide.",
        GlucoseClaimProblem.FormChanged => "Blanketten er ændret, så den ikke kan udfyldes automatisk.",
        GlucoseClaimProblem.Rejected => state.ProblemMessage ?? "Blanketten godtog ikke oplysningerne.",
        GlucoseClaimProblem.NotSaved => "Blanketten blev udfyldt, men den kunne ikke gemmes som PDF. Prøv igen.",
        GlucoseClaimProblem.Outdated => "Oplysningerne er ændret, siden blanketten blev udfyldt, så den blev ikke sendt. Se den nye blanket igennem, og send den igen.",
        GlucoseClaimProblem.TestMode => "Family Hub kører ikke i produktion, så intet blev sendt til Rubin Medical.",
        _ => "Der opstod en uventet fejl.",
    };

    /// <summary>The problem is one that may go away by itself (the form could not be reached, was too slow, the browser was missing).</summary>
    public static bool IsTemporary(GlucoseClaimProblem problem) =>
        problem is GlucoseClaimProblem.Unreachable or GlucoseClaimProblem.Timeout or GlucoseClaimProblem.BrowserMissing;

    // " i dag kl. 14:30".
    private static string SentWhen(GlucoseClaimStateDto state, DateTimeOffset now, TimeZoneInfo timeZone) =>
        state.SentAt is { } sent ? " " + GlucoseDeviceRules.When(sent, now, timeZone) : string.Empty;

    private static string? QuestionError(GlucoseClaimDetailsDto details, SensorClaimField question) => question.AnswerKind switch
    {
        SensorClaimAnswerKind.YesNo => details.AnswerText(question) is null ? YesNoError : null,
        SensorClaimAnswerKind.Moment => details.Error11Moment is null ? MomentError : null,
        _ => details.AnswerText(question) switch
        {
            null => AnswerError,
            { } text when text.Length > question.MaxLength => TooLong(question.MaxLength),
            _ => null,
        },
    };

    private static string TooLong(int max) => $"Højst {max} tegn.";

    private static string? YesNo(bool? value) => value switch
    {
        true => "Ja",
        false => "Nej",
        null => null,
    };

    private static string? CleanText(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string? NullIfEmpty(string text) => text.Length == 0 ? null : text;
}
