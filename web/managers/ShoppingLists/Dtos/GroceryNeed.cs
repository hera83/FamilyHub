namespace web.Managers.ShoppingLists.Dtos;

/// <summary>One amount of something the week needs – an ingredient line, a fixed item or an extra's grocery – before they are added up.</summary>
/// <param name="Quantity">The amount as a number, or null ("", "lidt").</param>
/// <param name="AmountText">The amount as written when it is not a number ("lidt") – otherwise empty.</param>
/// <param name="Source">Where it comes from: the dish ("Lasagne"), "Fast vare" or "Ekstra".</param>
/// <param name="IsFixed">
/// Chosen by the family – a fixed item or an extra's grocery: it always goes on the list, even if the grocery is a staple, and its name
/// is the line's.
/// </param>
public sealed record GroceryNeed(string Name, double? Quantity, string Unit, string AmountText, string Source, bool IsFixed = false);
