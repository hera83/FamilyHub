using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class MambenoIngredientSnapshotConfiguration : IEntityTypeConfiguration<MambenoIngredientSnapshot>
{
    public void Configure(EntityTypeBuilder<MambenoIngredientSnapshot> builder)
    {
        builder.Property(x => x.Content).HasMaxLength(MambenoIngredientSnapshot.MaxContentLength);
    }
}
