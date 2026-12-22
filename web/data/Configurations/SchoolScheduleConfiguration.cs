using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class SchoolScheduleConfiguration : IEntityTypeConfiguration<SchoolSchedule>
{
    public void Configure(EntityTypeBuilder<SchoolSchedule> builder)
    {
        builder.Property(x => x.Level).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.ClassLetter).HasMaxLength(SchoolSchedule.MaxClassLetterLength);
        builder.Property(x => x.FeedUrl).HasMaxLength(SchoolSchedule.MaxFeedUrlLength);
        builder.Property(x => x.Subjects).HasMaxLength(SchoolSchedule.MaxJsonLength);
        builder.Property(x => x.Periods).HasMaxLength(SchoolSchedule.MaxJsonLength);
        builder.Property(x => x.Cells).HasMaxLength(SchoolSchedule.MaxJsonLength);
        builder.Property(x => x.Adjustments).HasMaxLength(SchoolSchedule.MaxJsonLength);

        // Schedules saved before the column existed get an empty list, so the mapper can read them.
        builder.Property(x => x.Holidays).HasMaxLength(SchoolSchedule.MaxJsonLength).HasDefaultValue("[]");
        builder.HasIndex(x => x.Position);
    }
}
