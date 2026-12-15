using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class GlucosePreferenceConfiguration : IEntityTypeConfiguration<GlucosePreference>
{
    public void Configure(EntityTypeBuilder<GlucosePreference> builder)
    {
        // One decimal, e.g. 3,9 and 10,0. SQLite keeps decimals as text, so they are exact.
        builder.Property(x => x.LowMmolL).HasPrecision(3, 1);
        builder.Property(x => x.HighMmolL).HasPrecision(3, 1);
        builder.Property(x => x.ShownMemberIds).HasMaxLength(GlucosePreference.MaxShownMemberIdsLength);
    }
}
