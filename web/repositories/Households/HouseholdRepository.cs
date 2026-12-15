using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Data.Models;
using web.Repositories.Households.Dtos;
using web.Repositories.Households.Interfaces;
using web.Repositories.Households.Mappers;

namespace web.Repositories.Households;

// Singleton (the project's deviation 4): a short-lived WebDbContext per method from the factory.
public class HouseholdRepository(IDbContextFactory<WebDbContext> dbContextFactory) : IHouseholdRepository
{
    public async Task<HouseholdDto?> GetAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var name = await dbContext.Households.AsNoTracking()
            .OrderBy(x => x.CreatedAt)
            .Select(x => x.Name)
            .FirstOrDefaultAsync(cancellationToken);
        var members = await dbContext.FamilyMembers.AsNoTracking()
            .OrderBy(x => x.Position)
            .Select(HouseholdMapper.MemberToDtoExpression)
            .ToListAsync(cancellationToken);

        return name is null && members.Count == 0 ? null : HouseholdMapper.ToDto(name, members);
    }

    public async Task<HouseholdDto> SaveAsync(HouseholdDto household, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var row = await dbContext.Households.OrderBy(x => x.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        if (row is null)
        {
            row = new Household();
            dbContext.Households.Add(row);
        }
        row.Name = household.Name;

        var existing = await dbContext.FamilyMembers.ToDictionaryAsync(x => x.Id, cancellationToken);
        for (var position = 0; position < household.Members.Count; position++)
        {
            var member = household.Members[position];
            if (existing.Remove(member.Id, out var entity))
            {
                member.ApplyTo(entity, position);
            }
            else
            {
                dbContext.FamilyMembers.Add(member.ToEntity(position));
            }
        }

        // Members that are no longer in the household.
        dbContext.FamilyMembers.RemoveRange(existing.Values);

        await dbContext.SaveChangesAsync(cancellationToken);
        return HouseholdMapper.ToDto(row.Name, household.Members);
    }

    public async Task<bool> AnyAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.Households.AnyAsync(cancellationToken) || await dbContext.FamilyMembers.AnyAsync(cancellationToken);
    }
}
