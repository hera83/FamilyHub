using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class ListItemConfiguration : IEntityTypeConfiguration<ListItem>
{
    public void Configure(EntityTypeBuilder<ListItem> builder)
    {
        builder.Property(x => x.Text).HasMaxLength(ListItem.MaxTextLength);
        builder.Property(x => x.Note).HasMaxLength(ListItem.MaxNoteLength);
        builder.Property(x => x.Person).HasMaxLength(ListItem.MaxPersonLength);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(x => new { x.SectionId, x.Position });
    }
}
