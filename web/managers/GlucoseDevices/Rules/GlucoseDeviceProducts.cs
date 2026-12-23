using System.Globalization;
using web.Data.Models;
using web.Repositories.GlucoseDevices.Dtos;

namespace web.Managers.GlucoseDevices.Rules;

/// <summary>
/// What the box of a sensor says (REF, LOT, "Fremstillet" and "Holdbarhed"), which "Skiftet" asks for, so a sensor that does not
/// last its days can be claimed. Every field may be empty. Pure functions, unit-tested.
/// </summary>
public static class GlucoseDeviceProducts
{
    /// <summary>REF is at most this long (the column's length).</summary>
    public const int MaxReferenceLength = GlucoseDeviceChange.MaxReferenceLength;

    /// <summary>LOT has at most this many digits (fits a long).</summary>
    public const int MaxLotDigits = 18;

    /// <summary>"Fremstillet" can be picked this many years back; "Holdbarhed" as far back and ahead.</summary>
    public const int YearsAround = 5;

    public const string LotError = "LOT må kun have tal.";

    public const string DatesError = "Holdbarheden er før fremstillingsdatoen.";

    /// <summary>"sts-gs 003 " → "STS-GS 003": trimmed, one space between words, upper case as on the box. Null when empty.</summary>
    public static string? CleanReference(string? reference)
    {
        if (string.IsNullOrWhiteSpace(reference))
        {
            return null;
        }

        var cleaned = string.Join(' ', reference.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
        return cleaned.Length <= MaxReferenceLength ? cleaned : cleaned[..MaxReferenceLength].TrimEnd();
    }

    /// <summary>
    /// LOT as typed: empty is no LOT (and fine), otherwise only digits, at most <see cref="MaxLotDigits"/> and more than 0.
    /// False when it is not a LOT.
    /// </summary>
    public static bool TryParseLot(string? text, out long? lot)
    {
        lot = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        var digits = text.Trim();
        if (digits.Length > MaxLotDigits || !digits.All(char.IsAsciiDigit))
        {
            return false;
        }

        var value = long.Parse(digits, CultureInfo.InvariantCulture);
        if (value <= 0)
        {
            return false;
        }

        lot = value;
        return true;
    }

    /// <summary>The LOT as it is typed in the field: digits only, no thousands separator.</summary>
    public static string LotText(long? lot) => lot?.ToString(CultureInfo.InvariantCulture) ?? "";

    /// <summary>The box cleaned before it is saved: REF cleaned, a LOT of 0 or less dropped. Null when nothing is left.</summary>
    public static DeviceProductDto? Clean(DeviceProductDto? product)
    {
        if (product is null)
        {
            return null;
        }

        var cleaned = product with { Reference = CleanReference(product.Reference), Lot = product.Lot is > 0 ? product.Lot : null };
        return cleaned.IsEmpty ? null : cleaned;
    }

    /// <summary>"Fremstillet" may not be after "Holdbarhed". Nothing else is checked: an expired sensor can be registered.</summary>
    public static bool IsValid(DeviceProductDto? product) =>
        product is not { ManufacturedOn: { } made, ExpiresOn: { } expires } || made <= expires;
}
