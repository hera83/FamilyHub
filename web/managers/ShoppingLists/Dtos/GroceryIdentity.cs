namespace web.Managers.ShoppingLists.Dtos;

/// <summary>An ingredient recognised (or not) in the catalogue.</summary>
/// <param name="Key">What the same grocery is added up and remembered by ("mælk").</param>
/// <param name="Name">The name on the list ("Mælk").</param>
/// <param name="Grocery">What the catalogue knows, or null.</param>
/// <param name="IsExact">
/// The ingredient <em>is</em> the grocery ("Lun mælk" → Mælk). False when only the last or first word matched
/// ("røget laks" → Laks): the section and staple setting are borrowed, but it keeps its own name and key, and pack sizes and
/// units are not used (røget laks is not sold like laks).
/// </param>
public sealed record GroceryIdentity(string Key, string Name, Grocery? Grocery, bool IsExact);
