using web.Repositories.GroceryRules.Dtos;

namespace web.Repositories.GroceryRules.Interfaces;

public interface IGroceryRuleRepository
{
    Task<IReadOnlyList<GroceryRuleDto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves the family's rule for the grocery (insert or replace by key).</summary>
    Task SaveAsync(GroceryRuleDto rule, CancellationToken cancellationToken = default);

    /// <summary>Forgets the family's rule. False when there was none.</summary>
    Task<bool> DeleteAsync(string key, CancellationToken cancellationToken = default);

    Task<bool> AnyAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds the rules in one save. Used by the import of the old madplan.db.</summary>
    Task AddRangeAsync(IEnumerable<GroceryRuleDto> rules, CancellationToken cancellationToken = default);
}
