using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Data.Models;
using web.Repositories.FamilyLists.Dtos;
using web.Repositories.FamilyLists.Interfaces;
using web.Repositories.FamilyLists.Mappers;

namespace web.Repositories.FamilyLists;

// Singleton (the project's deviation 4): a short-lived WebDbContext per method from the factory.
public class FamilyListRepository(IDbContextFactory<WebDbContext> dbContextFactory) : IFamilyListRepository
{
    public async Task<IReadOnlyList<FamilyListDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.FamilyLists.AsNoTracking()
            .OrderBy(x => x.CreatedAt)
            .Select(FamilyListMapper.ToDtoExpression)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
    }

    public async Task<FamilyListDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.FamilyLists.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(FamilyListMapper.ToDtoExpression)
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<FamilyListLockDto?> GetLockAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.FamilyLists.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new FamilyListLockDto(x.PinHash))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<FamilyListDto> CreateAsync(FamilyListDto list, string? pinHash = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(list);
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = list.ToEntity(pinHash);
        dbContext.FamilyLists.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<FamilyListDto?> SaveAsync(FamilyListDto list, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(list);
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.FamilyLists
            .Include(x => x.Sections).ThenInclude(s => s.Items)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == list.Id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        list.ApplyTo(entity);

        var sections = entity.Sections.ToDictionary(x => x.Id);
        var items = entity.Sections.SelectMany(x => x.Items).ToDictionary(x => x.Id);
        var keptSections = new HashSet<Guid>();
        var keptItems = new HashSet<Guid>();

        for (var position = 0; position < list.Sections.Count; position++)
        {
            var sectionDto = list.Sections[position];
            if (!keptSections.Add(sectionDto.Id))
            {
                throw new ArgumentException("A section is on the list twice.", nameof(list));
            }

            if (sections.TryGetValue(sectionDto.Id, out var section))
            {
                sectionDto.ApplyTo(section, position);
            }
            else
            {
                section = new ListSection { Id = sectionDto.Id, ListId = entity.Id };
                sectionDto.ApplyTo(section, position);
                dbContext.ListSections.Add(section);
            }

            for (var itemPosition = 0; itemPosition < sectionDto.Items.Count; itemPosition++)
            {
                var itemDto = sectionDto.Items[itemPosition];
                if (!keptItems.Add(itemDto.Id))
                {
                    throw new ArgumentException("An item is on the list twice.", nameof(list));
                }

                if (items.TryGetValue(itemDto.Id, out var item))
                {
                    itemDto.ApplyTo(item, section.Id, itemPosition);
                }
                else
                {
                    dbContext.ListItems.Add(itemDto.ToEntity(section.Id, itemPosition));
                }
            }
        }

        // Items may have moved to another section: let EF see the new section ids before anything is deleted, so a
        // deleted section's cascade never takes an item with it that now belongs to another section.
        dbContext.ChangeTracker.DetectChanges();
        dbContext.ListItems.RemoveRange(items.Values.Where(x => !keptItems.Contains(x.Id)));
        dbContext.ListSections.RemoveRange(sections.Values.Where(x => !keptSections.Contains(x.Id)));

        await dbContext.SaveChangesAsync(cancellationToken);
        return await dbContext.FamilyLists.AsNoTracking()
            .Where(x => x.Id == list.Id)
            .Select(FamilyListMapper.ToDtoExpression)
            .AsSplitQuery()
            .FirstAsync(cancellationToken);
    }

    public async Task<bool> SetPinHashAsync(Guid id, string? pinHash, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.FamilyLists.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        entity.PinHash = pinHash;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.FamilyLists.Where(x => x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
    }
}
