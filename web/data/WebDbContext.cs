using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using web.Data.Models;

namespace web.Data;

/// <summary>The app's own database, app_dbs/app.db. Only repositories, the start-up code and DataProtection use it.</summary>
public class WebDbContext(DbContextOptions<WebDbContext> options) : DbContext(options), IDataProtectionKeyContext
{
    /// <summary>ASP.NET Core's keys (they protect the Google tokens). The framework's own table, without <see cref="EntityBase"/>.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public DbSet<LegacyImport> LegacyImports => Set<LegacyImport>();

    public DbSet<Household> Households => Set<Household>();

    public DbSet<FamilyMember> FamilyMembers => Set<FamilyMember>();

    public DbSet<GoogleAccount> GoogleAccounts => Set<GoogleAccount>();

    public DbSet<CalendarPreference> CalendarPreferences => Set<CalendarPreference>();

    public DbSet<CalendarSnapshot> CalendarSnapshots => Set<CalendarSnapshot>();

    public DbSet<SchoolSchedule> SchoolSchedules => Set<SchoolSchedule>();

    public DbSet<SchoolCalendarCache> SchoolCalendarCaches => Set<SchoolCalendarCache>();

    public DbSet<RecipeBookSnapshot> RecipeBookSnapshots => Set<RecipeBookSnapshot>();

    public DbSet<Dinner> Dinners => Set<Dinner>();

    public DbSet<FixedItem> FixedItems => Set<FixedItem>();

    public DbSet<GroceryRule> GroceryRules => Set<GroceryRule>();

    public DbSet<ShoppingMark> ShoppingMarks => Set<ShoppingMark>();

    public DbSet<GlucosePreference> GlucosePreferences => Set<GlucosePreference>();

    public DbSet<GlucoseDevice> GlucoseDevices => Set<GlucoseDevice>();

    public DbSet<GlucoseDeviceChange> GlucoseDeviceChanges => Set<GlucoseDeviceChange>();

    public DbSet<GlucoseClaimProfile> GlucoseClaimProfiles => Set<GlucoseClaimProfile>();

    public DbSet<GlucoseClaim> GlucoseClaims => Set<GlucoseClaim>();

    public DbSet<GlucoseClaimFile> GlucoseClaimFiles => Set<GlucoseClaimFile>();

    public DbSet<FamilyList> FamilyLists => Set<FamilyList>();

    public DbSet<ListSection> ListSections => Set<ListSection>();

    public DbSet<ListItem> ListItems => Set<ListItem>();

    public DbSet<MealPlanPreference> MealPlanPreferences => Set<MealPlanPreference>();

    public DbSet<MambenoIngredientSnapshot> MambenoIngredientSnapshots => Set<MambenoIngredientSnapshot>();

    public DbSet<MealPlanAiPreference> MealPlanAiPreferences => Set<MealPlanAiPreference>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(WebDbContext).Assembly);
    }

    // SQLite does not store DateTime.Kind. Every DateTime is UTC (project.md), so it is read back as UTC,
    // and a local time is converted before it is written.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcDateTimeConverter>();
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        SetTimestamps();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        SetTimestamps();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void SetTimestamps()
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<EntityBase>())
        {
            if (entry.State == EntityState.Added) entry.Entity.CreatedAt = now;
            if (entry.State is EntityState.Added or EntityState.Modified) entry.Entity.UpdatedAt = now;
        }
    }

    private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc),
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
