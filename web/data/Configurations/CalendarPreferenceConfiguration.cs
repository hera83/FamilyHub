using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class CalendarPreferenceConfiguration : IEntityTypeConfiguration<CalendarPreference>
{
    public void Configure(EntityTypeBuilder<CalendarPreference> builder)
    {
        builder.Property(x => x.CalendarId).HasMaxLength(CalendarPreference.MaxCalendarIdLength);
        builder.Property(x => x.Color).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(x => x.CalendarId).IsUnique();
    }
}
