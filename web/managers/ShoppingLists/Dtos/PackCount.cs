namespace web.Managers.ShoppingLists.Dtos;

/// <summary>A number of packs of one size, e.g. 2 × 400 g.</summary>
public readonly record struct PackCount(double Size, int Count)
{
    public double Total => Size * Count;
}
