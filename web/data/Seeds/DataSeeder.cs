namespace web.Data.Seeds;

/// <summary>Runs every seeder after the migrations at start-up (Program.cs).</summary>
public static class DataSeeder
{
    // No tables need start data yet.
    private static readonly ISeeder[] Seeders = [];

    public static async Task SeedAsync(WebDbContext context, CancellationToken cancellationToken = default)
    {
        foreach (var seeder in Seeders)
        {
            await seeder.SeedAsync(context, cancellationToken);
        }
    }
}
