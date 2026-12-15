using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class CalendarSnapshotConfiguration : IEntityTypeConfiguration<CalendarSnapshot>
{
    public void Configure(EntityTypeBuilder<CalendarSnapshot> builder)
    {
        builder.Property(x => x.Content).HasMaxLength(CalendarSnapshot.MaxContentLength);
    }
}
