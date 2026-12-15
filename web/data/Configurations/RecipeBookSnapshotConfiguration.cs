using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class RecipeBookSnapshotConfiguration : IEntityTypeConfiguration<RecipeBookSnapshot>
{
    public void Configure(EntityTypeBuilder<RecipeBookSnapshot> builder)
    {
        builder.Property(x => x.Content).HasMaxLength(RecipeBookSnapshot.MaxContentLength);
    }
}
