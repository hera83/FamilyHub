namespace web.Managers.Glucose.Dtos;

/// <summary>How adding a family member went. Offline and a refused key are thrown as <c>DexcomException</c> instead.</summary>
public enum AddGlucoseMemberResult
{
    Added,

    /// <summary>A field is empty or too long (see <c>GlucoseMemberRules</c>). Nothing was sent.</summary>
    Invalid,

    /// <summary>The family already has a member with that name (case ignored).</summary>
    NameTaken,

    /// <summary>Dexcom refused the user name or the password.</summary>
    LoginRejected,
}
