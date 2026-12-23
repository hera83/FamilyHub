using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class GlucoseClaimProfileConfiguration : IEntityTypeConfiguration<GlucoseClaimProfile>
{
    public void Configure(EntityTypeBuilder<GlucoseClaimProfile> builder)
    {
        builder.Property(x => x.PumpUserName).HasMaxLength(GlucoseClaimProfile.MaxNameLength);
        builder.Property(x => x.Guardian).HasMaxLength(GlucoseClaimProfile.MaxNameLength);
        builder.Property(x => x.Email).HasMaxLength(GlucoseClaimProfile.MaxEmailLength);
        builder.Property(x => x.Phone).HasMaxLength(GlucoseClaimProfile.MaxPhoneLength);
        builder.Property(x => x.Address).HasMaxLength(GlucoseClaimProfile.MaxAddressLength);
        builder.Property(x => x.PostalCode).HasMaxLength(GlucoseClaimProfile.MaxPostalCodeLength);
        builder.Property(x => x.City).HasMaxLength(GlucoseClaimProfile.MaxCityLength);
        builder.Property(x => x.PumpSerialNumber).HasMaxLength(GlucoseClaimProfile.MaxSerialNumberLength);
        builder.Property(x => x.Clinic).HasMaxLength(GlucoseClaimProfile.MaxClinicLength);
        builder.HasIndex(x => x.MemberId).IsUnique();
    }
}
