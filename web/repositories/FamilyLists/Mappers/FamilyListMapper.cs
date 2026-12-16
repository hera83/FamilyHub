using System.Linq.Expressions;
using web.Data.Models;
using web.Repositories.FamilyLists.Dtos;

namespace web.Repositories.FamilyLists.Mappers;

public static class FamilyListMapper
{
    public static readonly Expression<Func<FamilyList, FamilyListDto>> ToDtoExpression = x => new FamilyListDto
    {
        Id = x.Id,
        Name = x.Name,
        Date = x.Date,
        IsLocked = x.PinHash != null,
        ArchivedAt = x.ArchivedAt,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt,
        Sections = x.Sections.OrderBy(s => s.Position).Select(s => new ListSectionDto
        {
            Id = s.Id,
            Name = s.Name,
            Kind = s.Kind,
            Items = s.Items.OrderBy(i => i.Position).Select(i => new ListItemDto
            {
                Id = i.Id,
                Text = i.Text,
                Note = i.Note,
                Person = i.Person,
                MemberId = i.MemberId,
                Amount = i.Amount,
                Count = i.Count,
                Status = i.Status,
                CreatedAt = i.CreatedAt,
            }).ToList(),
        }).ToList(),
    };

    private static readonly Func<FamilyList, FamilyListDto> CompiledToDto = ToDtoExpression.Compile();

    /// <summary>A list in memory with its sections and items loaded.</summary>
    public static FamilyListDto ToDto(this FamilyList entity) => CompiledToDto(entity);

    /// <summary>A new list with its sections and items, keeping their ids.</summary>
    public static FamilyList ToEntity(this FamilyListDto dto, string? pinHash)
    {
        var entity = new FamilyList { Id = dto.Id, PinHash = pinHash };
        dto.ApplyTo(entity);
        entity.Sections = [.. dto.Sections.Select((section, position) => section.ToEntity(dto.Id, position))];
        return entity;
    }

    /// <summary>The list's own fields. The PIN code and the sections are not touched.</summary>
    public static void ApplyTo(this FamilyListDto dto, FamilyList entity)
    {
        entity.Name = dto.Name;
        entity.Date = dto.Date;
        entity.ArchivedAt = dto.ArchivedAt;
    }

    public static ListSection ToEntity(this ListSectionDto dto, Guid listId, int position)
    {
        var entity = new ListSection { Id = dto.Id, ListId = listId };
        dto.ApplyTo(entity, position);
        entity.Items = [.. dto.Items.Select((item, itemPosition) => item.ToEntity(dto.Id, itemPosition))];
        return entity;
    }

    public static void ApplyTo(this ListSectionDto dto, ListSection entity, int position)
    {
        entity.Name = dto.Name;
        entity.Kind = dto.Kind;
        entity.Position = position;
    }

    public static ListItem ToEntity(this ListItemDto dto, Guid sectionId, int position)
    {
        var entity = new ListItem { Id = dto.Id };
        dto.ApplyTo(entity, sectionId, position);
        return entity;
    }

    /// <summary>Every field of the item, also its section (an item may move) and place.</summary>
    public static void ApplyTo(this ListItemDto dto, ListItem entity, Guid sectionId, int position)
    {
        entity.SectionId = sectionId;
        entity.Text = dto.Text;
        entity.Note = dto.Note;
        entity.Person = dto.Person;
        entity.MemberId = dto.MemberId;
        entity.Amount = dto.Amount;
        entity.Count = dto.Count;
        entity.Status = dto.Status;
        entity.Position = position;
    }
}
