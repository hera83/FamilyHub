using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class SchoolCalendarCacheConfiguration : IEntityTypeConfiguration<SchoolCalendarCache>
{
    public void Configure(EntityTypeBuilder<SchoolCalendarCache> builder)
    {
        builder.Property(x => x.Source).HasMaxLength(SchoolCalendarCache.MaxSourceLength);
        builder.Property(x => x.Events).HasMaxLength(SchoolCalendarCache.MaxJsonLength);
        builder.Property(x => x.Changes).HasMaxLength(SchoolCalendarCache.MaxJsonLength);
        builder.HasIndex(x => x.ScheduleId).IsUnique();
    }
}
