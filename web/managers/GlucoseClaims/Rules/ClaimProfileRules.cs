using web.Data.Models;
using web.Managers.GlucoseClaims.Dtos;
using web.Repositories.GlucoseClaimProfiles.Dtos;

namespace web.Managers.GlucoseClaims.Rules;

/// <summary>
/// A member's details for a sensor claim, as the claim form asks for them: the fields and their Danish names, how a typed value is
/// cleaned (the phone and the postal code in the form's format), which values are not valid, and what a claim still needs.
/// Every field is optional to save. Pure functions, unit-tested.
/// </summary>
public static class ClaimProfileRules
{
    /// <summary>Every field, in the form's order.</summary>
    public static readonly IReadOnlyList<ClaimProfileField> All = Enum.GetValues<ClaimProfileField>();

    /// <summary>What a claim needs: every field but the guardian, as on the form.</summary>
    public static readonly IReadOnlyList<ClaimProfileField> Required = [.. All.Where(f => f != ClaimProfileField.Guardian)];

    public const string EmailError = "Skriv en e-mail som navn@eksempel.dk.";

    public const string PhoneError = "Skriv et dansk telefonnummer med 8 cifre, fx 12 34 56 78.";

    public const string SerialNumberDigitsError = "Serienummeret må kun have cifre.";

    public const string SerialNumberLengthError = "Serienummeret skal have mindst 6 cifre.";

    /// <summary>The shortest serial number the form takes (a number field with at least 6 digits).</summary>
    public const int MinSerialNumberLength = 6;

    public const string PostalCodeError = "Postnummeret skal have 4 cifre.";

    // Characters people put in a phone number that are not part of it.
    private static readonly char[] PhoneSeparators = [' ', '-', '.', '(', ')', '/'];

    /// <summary>The field's name as on the form: "Pumpebrugerens navn", "Postnr." …</summary>
    public static string Label(this ClaimProfileField field) => field switch
    {
        ClaimProfileField.PumpUserName => "Pumpebrugerens navn",
        ClaimProfileField.Guardian => "Eventuelt værge",
        ClaimProfileField.Email => "E-mail",
        ClaimProfileField.Phone => "Telefon",
        ClaimProfileField.Address => "Adresse",
        ClaimProfileField.PostalCode => "Postnr.",
        ClaimProfileField.City => "By",
        ClaimProfileField.PumpSerialNumber => "Serienummer Tandem insulinpumpe",
        _ => "Klinik",
    };

    /// <summary>The field in a sentence: "Mangler e-mail og telefon til reklamation."</summary>
    public static string MissingName(this ClaimProfileField field) => field switch
    {
        ClaimProfileField.PumpUserName => "pumpebrugerens navn",
        ClaimProfileField.Guardian => "værge",
        ClaimProfileField.Email => "e-mail",
        ClaimProfileField.Phone => "telefon",
        ClaimProfileField.Address => "adresse",
        ClaimProfileField.PostalCode => "postnummer",
        ClaimProfileField.City => "by",
        ClaimProfileField.PumpSerialNumber => "pumpens serienummer",
        _ => "klinik",
    };

    /// <summary>How long the typed value may be. The phone and the postal code may be typed with spaces and "+" or "DK-".</summary>
    public static int MaxInputLength(this ClaimProfileField field) => field switch
    {
        ClaimProfileField.PumpUserName or ClaimProfileField.Guardian => GlucoseClaimProfile.MaxNameLength,
        ClaimProfileField.Email => GlucoseClaimProfile.MaxEmailLength,
        ClaimProfileField.Phone => GlucoseClaimProfile.MaxPhoneLength,
        ClaimProfileField.Address => GlucoseClaimProfile.MaxAddressLength,
        ClaimProfileField.PostalCode => 7,
        ClaimProfileField.City => GlucoseClaimProfile.MaxCityLength,
        ClaimProfileField.PumpSerialNumber => GlucoseClaimProfile.MaxSerialNumberLength,
        _ => GlucoseClaimProfile.MaxClinicLength,
    };

    /// <summary>The field's value in the details.</summary>
    public static string? Value(this GlucoseClaimProfileDto profile, ClaimProfileField field) => field switch
    {
        ClaimProfileField.PumpUserName => profile.PumpUserName,
        ClaimProfileField.Guardian => profile.Guardian,
        ClaimProfileField.Email => profile.Email,
        ClaimProfileField.Phone => profile.Phone,
        ClaimProfileField.Address => profile.Address,
        ClaimProfileField.PostalCode => profile.PostalCode,
        ClaimProfileField.City => profile.City,
        ClaimProfileField.PumpSerialNumber => profile.PumpSerialNumber,
        _ => profile.Clinic,
    };

    /// <summary>The details with the field set to <paramref name="value"/>.</summary>
    public static GlucoseClaimProfileDto With(this GlucoseClaimProfileDto profile, ClaimProfileField field, string? value) => field switch
    {
        ClaimProfileField.PumpUserName => profile with { PumpUserName = value },
        ClaimProfileField.Guardian => profile with { Guardian = value },
        ClaimProfileField.Email => profile with { Email = value },
        ClaimProfileField.Phone => profile with { Phone = value },
        ClaimProfileField.Address => profile with { Address = value },
        ClaimProfileField.PostalCode => profile with { PostalCode = value },
        ClaimProfileField.City => profile with { City = value },
        ClaimProfileField.PumpSerialNumber => profile with { PumpSerialNumber = value },
        _ => profile with { Clinic = value },
    };

    /// <summary>
    /// The typed value cleaned before it is saved. Null when empty. Text is trimmed with one space between words; the phone is
    /// "00" + country code + number (<see cref="CleanPhone"/>), the postal code four digits (<see cref="CleanPostalCode"/>), the
    /// e-mail without spaces at the ends and the serial number without spaces and hyphens. Does not check the value (<see cref="Error"/>).
    /// </summary>
    public static string? Clean(ClaimProfileField field, string? value) => field switch
    {
        ClaimProfileField.Email => string.IsNullOrWhiteSpace(value) ? null : value.Trim(),
        ClaimProfileField.Phone => CleanPhone(value),
        ClaimProfileField.PostalCode => CleanPostalCode(value),
        ClaimProfileField.PumpSerialNumber => CleanSerialNumber(value),
        _ => CleanText(value, MaxSavedLength(field)),
    };

    /// <summary>Every field cleaned (<see cref="Clean(ClaimProfileField, string?)"/>).</summary>
    public static GlucoseClaimProfileDto Clean(GlucoseClaimProfileDto profile) =>
        All.Aggregate(profile, (cleaned, field) => cleaned.With(field, Clean(field, profile.Value(field))));

    /// <summary>
    /// "12 34 56 78", "+45 12 34 56 78" and "45 12345678" → "004512345678": the form's format with "00" and the country code.
    /// Spaces, hyphens, dots, slashes and brackets go, "+" becomes "00", and 8 digits are a Danish number. Null when empty.
    /// </summary>
    public static string? CleanPhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return null;
        }

        var cleaned = string.Concat(phone.Trim().Where(c => !PhoneSeparators.Contains(c)));
        if (cleaned.StartsWith('+'))
        {
            cleaned = "00" + cleaned[1..];
        }

        if (cleaned.All(char.IsAsciiDigit))
        {
            if (cleaned.Length == 8)
            {
                cleaned = "0045" + cleaned;
            }
            else if (cleaned.Length == 10 && cleaned.StartsWith("45", StringComparison.Ordinal))
            {
                cleaned = "00" + cleaned;
            }
        }

        return cleaned.Length == 0 ? null : cleaned;
    }

    /// <summary>"123 456" and "123-456" → "123456": the form's number field. Letters stay, so they get an error. Null when empty.</summary>
    public static string? CleanSerialNumber(string? serialNumber)
    {
        if (string.IsNullOrWhiteSpace(serialNumber))
        {
            return null;
        }

        var cleaned = string.Concat(serialNumber.Where(c => !char.IsWhiteSpace(c) && c != '-')).ToUpperInvariant();
        return cleaned.Length <= GlucoseClaimProfile.MaxSerialNumberLength ? cleaned : cleaned[..GlucoseClaimProfile.MaxSerialNumberLength];
    }

    /// <summary>"DK-8000", "dk 8000" and "8000" → "8000". Null when empty.</summary>
    public static string? CleanPostalCode(string? postalCode)
    {
        if (string.IsNullOrWhiteSpace(postalCode))
        {
            return null;
        }

        var cleaned = string.Concat(postalCode.Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();
        if (cleaned.StartsWith("DK", StringComparison.Ordinal))
        {
            cleaned = cleaned[2..].TrimStart('-');
        }

        return cleaned.Length == 0 ? null : cleaned;
    }

    /// <summary>
    /// The error to show under the field for the typed value, or null when it is fine. An empty field is always fine: what a claim
    /// still needs is <see cref="Missing"/>. Only the e-mail, the phone, the postal code and the serial number can be wrong, as
    /// the claim form checks them: a Danish phone number (0045 and 8 digits) and a serial number with at least 6 digits.
    /// </summary>
    public static string? Error(ClaimProfileField field, string? value)
    {
        var cleaned = Clean(field, value);
        if (cleaned is null)
        {
            return null;
        }

        return field switch
        {
            ClaimProfileField.Email when !IsEmail(cleaned) => EmailError,
            ClaimProfileField.Phone when !IsPhone(cleaned) => PhoneError,
            ClaimProfileField.PostalCode when !(cleaned.Length == 4 && cleaned.All(char.IsAsciiDigit)) => PostalCodeError,
            ClaimProfileField.PumpSerialNumber when !cleaned.All(char.IsAsciiDigit) => SerialNumberDigitsError,
            ClaimProfileField.PumpSerialNumber when cleaned.Length < MinSerialNumberLength => SerialNumberLengthError,
            _ => null,
        };
    }

    /// <summary>No field has an error (<see cref="Error"/>).</summary>
    public static bool IsValid(GlucoseClaimProfileDto profile) => All.All(field => Error(field, profile.Value(field)) is null);

    /// <summary>
    /// The fields a claim needs that are not filled in, or that are saved but not valid any more (a foreign phone number or a serial
    /// number with letters from before the form's rules were known), in the form's order. Every one of them when there are no details.
    /// </summary>
    public static IReadOnlyList<ClaimProfileField> Missing(GlucoseClaimProfileDto? profile) =>
        [.. Required.Where(field => string.IsNullOrWhiteSpace(profile?.Value(field)) || Error(field, profile!.Value(field)) is not null)];

    /// <summary>Everything a claim needs is filled in and valid.</summary>
    public static bool IsReady(GlucoseClaimProfileDto? profile) => Missing(profile).Count == 0;

    /// <summary>
    /// The line under the member's name on Dexcom-indstillinger: "Oplysningerne til reklamation er ikke udfyldt.", "Mangler e-mail og
    /// telefon til reklamation." (one or two fields), "Mangler 5 af 8 oplysninger til reklamation." or "… er udfyldt.".
    /// </summary>
    public static string StatusText(GlucoseClaimProfileDto? profile)
    {
        if (profile is null || profile.IsEmpty)
        {
            return "Oplysningerne til reklamation er ikke udfyldt.";
        }

        var missing = Missing(profile);
        return missing.Count switch
        {
            0 => "Oplysningerne til reklamation er udfyldt.",
            1 => $"Mangler {missing[0].MissingName()} til reklamation.",
            2 => $"Mangler {missing[0].MissingName()} og {missing[1].MissingName()} til reklamation.",
            _ => $"Mangler {missing.Count} af {Required.Count} oplysninger til reklamation.",
        };
    }

    private static int MaxSavedLength(ClaimProfileField field) =>
        field == ClaimProfileField.PostalCode ? GlucoseClaimProfile.MaxPostalCodeLength : field.MaxInputLength();

    private static string? CleanText(string? text, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var cleaned = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return cleaned.Length <= maxLength ? cleaned : cleaned[..maxLength].TrimEnd();
    }

    // Rough on purpose, so a real address is never refused: one "@", no spaces, and a dot inside the domain.
    private static bool IsEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 0 || at != email.LastIndexOf('@') || email.Length > GlucoseClaimProfile.MaxEmailLength || email.Any(char.IsWhiteSpace))
        {
            return false;
        }

        var domain = email[(at + 1)..];
        var dot = domain.IndexOf('.');
        return dot > 0 && !domain.EndsWith('.') && !domain.Contains("..", StringComparison.Ordinal);
    }

    // The form only takes "0045" and digits, and a Danish number has 8.
    private static bool IsPhone(string phone) =>
        phone.Length == 12 && phone.StartsWith("0045", StringComparison.Ordinal) && phone.All(char.IsAsciiDigit);
}
