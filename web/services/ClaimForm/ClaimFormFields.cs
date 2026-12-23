using System.Globalization;
using System.Net;
using web.Services.ClaimForm.Dtos.Fill;

namespace web.Services.ClaimForm;

/// <summary>How a field on the form is filled.</summary>
public enum ClaimFormFieldKind
{
    Radio,
    Select,
    Text,
    Date,
}

/// <summary>One value to put in one field on the form.</summary>
public sealed record ClaimFormEntry(ClaimFormFieldKind Kind, string Uuid, string Value, string Label);

/// <summary>
/// The claim form's fields (their data-uuid on the page) and the values of its choices, in one place. Found by reading the form's
/// definition (/forms/&lt;id&gt;/json) and tried for all 17 G7 combinations without sending (step 77). If the form is changed, the
/// service says which field is missing (<see cref="ClaimFormProblem.FormChanged"/>).
/// </summary>
public static class ClaimFormFields
{
    public const string Logo = "fac9ce72-3745-4089-9595-1ba78a07036b";
    public const string Service = "278941d1-a187-4a5c-8245-64f781c85359";
    public const string PumpUserName = "cec62f62-847e-4c54-9af5-4cce371e5733";
    public const string Guardian = "0ab1a153-afde-45cf-a892-64f3db94eecb";
    public const string Email = "e3482c36-3d94-4e22-af59-49ec6dd5b3af";
    public const string Phone = "622a7cbe-a142-4732-8248-5034f3dddb60";
    public const string Address = "b7d36311-db19-43d0-8831-ffaa63bd38ae";
    public const string PostalCode = "e2436f41-2f9c-4d14-ba2f-ce62a5057445";
    public const string City = "cde1b295-8c73-489d-9f24-df98c769fa9d";
    public const string PumpSerialNumber = "0f2b7a0a-bcc3-41e5-9651-62da87ff770c";
    public const string Clinic = "2d649b82-6bf2-4a26-be5b-78dbf009093e";
    public const string Product = "dcffbb05-3ce1-4576-bb6e-ba5c887917bf";
    public const string Lot = "b482eaa9-b517-409a-ab67-7ca051b8aad9";
    public const string ExpiresOn = "0e48c655-cf04-4422-aa6b-cd0d2a8efc55";
    public const string InsertedOn = "415bbadd-676a-41fa-a4d3-2c5b0b6661d0";
    public const string FailedOn = "87029287-1921-4e19-8bf5-098b202e84b9";
    public const string Placement = "356b5043-ed4a-4f76-b88f-49f72fb0b34b";
    public const string Issue = "e2562693-249b-4698-8f82-0e0e4d80b642";
    public const string Overpatch = "cc04b867-a524-4ed1-8823-e0682e9f23c8";
    public const string PumpErrorMessage = "50f865cb-5af3-48f0-bc2c-5e6fe8dec114";

    /// <summary>»Rengjorde du indstiksstedet …« for the loose adhesive and the sensor that stopped showing values.</summary>
    public const string CleanedSiteA = "819b20d2-0de6-4b15-9596-56208fa33993";

    public const string MissingValuesFor = "54cc9ef4-2e7f-45d4-9c8e-84d897deb703";
    public const string Calibrated = "3ca673cf-24a3-469d-994a-5ebd19da294f";
    public const string WrongValues = "d9539e6d-2076-409e-9351-2f961585afe3";
    public const string Description = "c0494c2e-7993-410f-a3cc-775e2cd84518";
    public const string Error11Moment = "bf505061-d38b-48e4-9927-9a74f1834b50";

    /// <summary>»Rengjorde du indstiksstedet …« for sensor error 11 and the wrong values.</summary>
    public const string CleanedSiteB = "90c9e9e8-d88b-4943-a9ee-0b1becbbb92c";

    public const string CorrectInformation = "a0ca1f85-931c-419e-958f-cca93bc9dd5c";

    public const string LogoText = "Jeg bekræfter, at emballagen til sensoren er mærket med et klistermærke med Rubin Medical logo.";
    public const string ServiceClaim = "Reklamation";
    public const string ProductG7 = "1050";
    public const string CorrectInformationText = "Jeg bekræfter, at alle oplysninger er korrekte og sandfærdige.";
    public const string Yes = "Ja";
    public const string No = "Nej";
    public const string WarmUpText = "Under sensorens opvarmningsperiode";
    public const string MidSessionText = "Midt i igangværende sensorsession";

    /// <summary>The form's value for each issue on the G7 list.</summary>
    public static string IssueValue(SensorIssue issue) => issue switch
    {
        SensorIssue.StuckInApplicator => "1109",
        SensorIssue.AdhesiveLoosened => "1186",
        SensorIssue.StoppedShowingValues => "1143",
        SensorIssue.SensorError11 => "1091",
        SensorIssue.WrongValues => "1140",
        SensorIssue.CouldNotPair => "1139",
        SensorIssue.Other => "1043",
        _ => throw new ArgumentOutOfRangeException(nameof(issue), issue, null)
    };

    /// <summary>The choices the service needs on the form: field and value. All must exist, otherwise the form has been changed.</summary>
    public static IReadOnlyList<(string Uuid, string Value)> RequiredChoices { get; } =
    [
        (Logo, LogoText), (Service, ServiceClaim), (Product, ProductG7),
        .. Enum.GetValues<SensorIssue>().Select(issue => (Issue, IssueValue(issue))),
        (Overpatch, Yes), (Overpatch, No), (CleanedSiteA, Yes), (CleanedSiteA, No), (CleanedSiteB, Yes), (CleanedSiteB, No),
        (Calibrated, Yes), (Calibrated, No), (Error11Moment, WarmUpText), (Error11Moment, MidSessionText),
        (CorrectInformation, CorrectInformationText),
    ];

    /// <summary>Every field the service fills, in the order it fills them, with a Danish name for messages.</summary>
    public static IReadOnlyList<(string Uuid, string Label)> AllFields { get; } =
    [
        (Logo, "Klistermærke med Rubin Medical logo"), (Service, "Forespørgsel"), (PumpUserName, "Pumpebrugerens navn"),
        (Guardian, "Eventuelt værge"), (Email, "E-mail"), (Phone, "Telefon"), (Address, "Adresse"), (PostalCode, "Postnr."),
        (City, "By"), (PumpSerialNumber, "Serienummer Tandem insulinpumpe"), (Clinic, "Klinik"), (Product, "Produkt"),
        (Lot, "Sensorens LOT-nummer"), (ExpiresOn, "Sensorens udløbsdato"), (InsertedOn, "Isætningsdato"),
        (FailedOn, "Datoen hvor sensoren fejlede"), (Placement, "Placering"), (Issue, "Hvilken fejl oplevede du med G7 sensoren?"),
        (Overpatch, "Brugte du Dexcom Overpatch?"), (PumpErrorMessage, "Hvilken fejlmeddelelse fik du i din Tandem insulinpumpe?"),
        (CleanedSiteA, "Rengjorde du indstiksstedet med en spritsserviet?"),
        (MissingValuesFor, "Hvor lang tid manglede sensorværdier, før du fjernede sensoren?"),
        (Calibrated, "Har du forsøgt at kalibrere sensoren?"), (WrongValues, "Eksempler på misvisende værdier (CGM + BG)"),
        (Description, "Beskrivelse"), (Error11Moment, "Hvornår fik du sensorfejl 11?"),
        (CleanedSiteB, "Rengjorde du indstiksstedet med en spritsserviet?"),
        (CorrectInformation, "Informationen i reklamationsformularen"),
    ];

    public static string LabelOf(string uuid) => AllFields.FirstOrDefault(x => x.Uuid == uuid).Label ?? uuid;

    /// <summary>The fields before the product: the confirmation, »Reklamation« and the pump user.</summary>
    public static IReadOnlyList<ClaimFormEntry> PumpUser(FillRequestDto request)
    {
        List<ClaimFormEntry> entries =
        [
            Entry(ClaimFormFieldKind.Radio, Logo, LogoText),
            Entry(ClaimFormFieldKind.Select, Service, ServiceClaim),
            Entry(ClaimFormFieldKind.Text, PumpUserName, Required(request.PumpUserName, PumpUserName)),
        ];
        if (!string.IsNullOrWhiteSpace(request.Guardian))
        {
            entries.Add(Entry(ClaimFormFieldKind.Text, Guardian, request.Guardian.Trim()));
        }

        entries.AddRange(
        [
            Entry(ClaimFormFieldKind.Text, Email, Required(request.Email, Email)),
            Entry(ClaimFormFieldKind.Text, Phone, Required(request.Phone, Phone)),
            Entry(ClaimFormFieldKind.Text, Address, Required(request.Address, Address)),
            Entry(ClaimFormFieldKind.Text, PostalCode, "DK-" + Required(request.PostalCode, PostalCode)),
            Entry(ClaimFormFieldKind.Text, City, Required(request.City, City)),
            Entry(ClaimFormFieldKind.Text, PumpSerialNumber, Required(request.PumpSerialNumber, PumpSerialNumber)),
            Entry(ClaimFormFieldKind.Text, Clinic, Required(request.Clinic, Clinic)),
        ]);
        return entries;
    }

    /// <summary>The sensor's fields, which the form shows when the product is chosen.</summary>
    public static IReadOnlyList<ClaimFormEntry> Sensor(FillRequestDto request) =>
    [
        Entry(ClaimFormFieldKind.Text, Lot, Required(request.Lot, Lot)),
        Entry(ClaimFormFieldKind.Date, ExpiresOn, Date(request.ExpiresOn)),
        Entry(ClaimFormFieldKind.Date, InsertedOn, Date(request.InsertedOn)),
        Entry(ClaimFormFieldKind.Date, FailedOn, Date(request.FailedOn)),
        Entry(ClaimFormFieldKind.Text, Placement, Required(request.Placement, Placement)),
    ];

    /// <summary>The issue's own questions, in the order the form shows them, exactly as the form's conditions.</summary>
    public static IReadOnlyList<ClaimFormEntry> Answers(FillRequestDto request) => request.Issue switch
    {
        SensorIssue.AdhesiveLoosened =>
        [
            Entry(ClaimFormFieldKind.Radio, Overpatch, YesNo(request.UsedOverpatch, Overpatch)),
            Entry(ClaimFormFieldKind.Radio, CleanedSiteA, YesNo(request.CleanedSite, CleanedSiteA)),
        ],
        SensorIssue.StoppedShowingValues =>
        [
            Entry(ClaimFormFieldKind.Text, PumpErrorMessage, Required(request.PumpErrorMessage, PumpErrorMessage)),
            Entry(ClaimFormFieldKind.Radio, CleanedSiteA, YesNo(request.CleanedSite, CleanedSiteA)),
            Entry(ClaimFormFieldKind.Text, MissingValuesFor, Required(request.MissingValuesFor, MissingValuesFor)),
        ],
        SensorIssue.SensorError11 =>
        [
            Entry(ClaimFormFieldKind.Radio, Error11Moment, request.Error11Moment switch
            {
                Dtos.Fill.Error11Moment.WarmUp => WarmUpText,
                Dtos.Fill.Error11Moment.MidSession => MidSessionText,
                _ => throw Missing(Error11Moment)
            }),
            Entry(ClaimFormFieldKind.Radio, CleanedSiteB, YesNo(request.CleanedSite, CleanedSiteB)),
        ],
        SensorIssue.WrongValues =>
        [
            Entry(ClaimFormFieldKind.Radio, Calibrated, YesNo(request.Calibrated, Calibrated)),
            Entry(ClaimFormFieldKind.Text, WrongValues, Required(request.WrongValues, WrongValues)),
            Entry(ClaimFormFieldKind.Radio, CleanedSiteB, YesNo(request.CleanedSite, CleanedSiteB)),
        ],
        SensorIssue.Other => [Entry(ClaimFormFieldKind.Text, Description, Required(request.Description, Description))],
        _ => []
    };

    public static ClaimFormEntry IssueEntry(FillRequestDto request) =>
        Entry(ClaimFormFieldKind.Select, Issue, IssueValue(request.Issue));

    public static ClaimFormEntry CorrectInformationEntry() =>
        Entry(ClaimFormFieldKind.Radio, CorrectInformation, CorrectInformationText);

    /// <summary>Every value the form must have in what it would send.</summary>
    public static IReadOnlyList<ClaimFormEntry> All(FillRequestDto request) =>
    [
        .. PumpUser(request),
        Entry(ClaimFormFieldKind.Select, Product, ProductG7),
        .. Sensor(request),
        IssueEntry(request),
        .. Answers(request),
        CorrectInformationEntry(),
    ];

    private static ClaimFormEntry Entry(ClaimFormFieldKind kind, string uuid, string value) => new(kind, uuid, value, LabelOf(uuid));

    private static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Required(string? value, string uuid) =>
        string.IsNullOrWhiteSpace(value) ? throw Missing(uuid) : value.Trim();

    private static string YesNo(bool? value, string uuid) => value switch
    {
        true => Yes,
        false => No,
        null => throw Missing(uuid)
    };

    private static ClaimFormException Missing(string uuid) =>
        new(HttpStatusCode.BadRequest, ClaimFormProblem.Rejected, $"Svaret på »{LabelOf(uuid)}« mangler.");
}
