namespace web.Data.Models;

/// <summary>A grocery crossed out, or a staple marked as missing, in one week. One row per week and grocery key (unique index).</summary>
public class ShoppingMark : EntityBase
{
    /// <summary>The Monday of the week.</summary>
    public DateOnly Week { get; set; }

    public string Key { get; set; } = string.Empty;

    public ShoppingMarkFlags Marks { get; set; }
}
