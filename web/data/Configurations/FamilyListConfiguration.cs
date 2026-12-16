using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class FamilyListConfiguration : IEntityTypeConfiguration<FamilyList>
{
    public void Configure(EntityTypeBuilder<FamilyList> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(FamilyList.MaxNameLength);
        builder.Property(x => x.PinHash).HasMaxLength(FamilyList.MaxPinHashLength);
        builder.HasMany(x => x.Sections).WithOne().HasForeignKey(x => x.ListId).OnDelete(DeleteBehavior.Cascade);
    }
}
