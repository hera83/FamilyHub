namespace web.Data.Models;

/// <summary>Base for every table in app.db: a UUIDv7 id and UTC timestamps, set by <see cref="WebDbContext"/> when saving.</summary>
public abstract class EntityBase
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
