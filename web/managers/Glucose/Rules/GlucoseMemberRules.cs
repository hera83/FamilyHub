using System.Globalization;
using web.Extensions;
using web.Managers.Glucose.Dtos;

namespace web.Managers.Glucose.Rules;

/// <summary>The rules for adding a family member to the glucose API, shared by the settings page and the manager. Pure functions – unit-tested.</summary>
public static class GlucoseMemberRules
{
    /// <summary>The glucose API's limit for the name, the user name and the password.</summary>
    public const int MaxLength = 200;

    /// <summary>The name without spaces around it, or null when it is empty or too long.</summary>
    public static string? CleanName(string? name) => Clean(name);

    /// <summary>The Dexcom user name without spaces around it, or null when it is empty or too long.</summary>
    public static string? CleanAccountName(string? accountName) => Clean(accountName);

    /// <summary>The password is sent as typed – spaces may belong to it – but it must not be empty or too long.</summary>
    public static bool IsValidPassword(string? password) => !string.IsNullOrEmpty(password) && password.Length <= MaxLength;

    /// <summary>The draft ready to send, or null when a field is not valid.</summary>
    public static GlucoseMemberDraft? Cleaned(GlucoseMemberDraft draft) =>
        CleanName(draft.Name) is { } name && CleanAccountName(draft.AccountName) is { } accountName && IsValidPassword(draft.Password)
            ? new GlucoseMemberDraft { Name = name, AccountName = accountName, Password = draft.Password }
            : null;

    /// <summary>The family already has a member with this name. The glucose API compares names with case ignored.</summary>
    public static bool IsNameTaken(string name, IEnumerable<GlucoseMember> members) =>
        CleanName(name) is { } cleaned &&
        members.Any(m => string.Compare(m.Name.Trim(), cleaned, DanishFormatHelper.Culture, CompareOptions.IgnoreCase) == 0);

    private static string? Clean(string? value) =>
        value?.Trim() is { Length: > 0 and <= MaxLength } trimmed ? trimmed : null;
}
