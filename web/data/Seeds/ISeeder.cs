namespace web.Data.Seeds;

/// <summary>Start data for one table or purpose. Runs at every start, in all environments, so it must be idempotent.</summary>
public interface ISeeder
{
    Task SeedAsync(WebDbContext context, CancellationToken cancellationToken = default);
}
