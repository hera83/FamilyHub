using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class FamilyMemberConfiguration : IEntityTypeConfiguration<FamilyMember>
{
    public void Configure(EntityTypeBuilder<FamilyMember> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(FamilyMember.MaxNameLength);
        builder.Property(x => x.Color).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(x => x.Position);
    }
}
