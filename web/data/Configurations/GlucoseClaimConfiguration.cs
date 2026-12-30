using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class GlucoseClaimConfiguration : IEntityTypeConfiguration<GlucoseClaim>
{
    public void Configure(EntityTypeBuilder<GlucoseClaim> builder)
    {
        builder.Property(x => x.Reference).HasMaxLength(GlucoseClaim.MaxReferenceLength);
        builder.Property(x => x.Lot).HasMaxLength(GlucoseClaim.MaxLotLength);
        builder.Property(x => x.Placement).HasMaxLength(GlucoseClaim.MaxTextLength);
        builder.Property(x => x.Issue).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.PumpErrorMessage).HasMaxLength(GlucoseClaim.MaxTextLength);
        builder.Property(x => x.MissingValuesFor).HasMaxLength(GlucoseClaim.MaxTextLength);
        builder.Property(x => x.Error11Moment).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.WrongValues).HasMaxLength(GlucoseClaim.MaxTextLength);
        builder.Property(x => x.Description).HasMaxLength(GlucoseClaim.MaxDescriptionLength);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Problem).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.ProblemMessage).HasMaxLength(GlucoseClaim.MaxProblemMessageLength);
        builder.Property(x => x.FilledFieldsJson).HasMaxLength(20000);
        builder.Property(x => x.ReceiptReference).HasMaxLength(GlucoseClaim.MaxReceiptReferenceLength);
        builder.Property(x => x.ReceiptRequestId).HasMaxLength(GlucoseClaim.MaxReceiptReferenceLength);
        builder.Property(x => x.ReceiptText).HasMaxLength(GlucoseClaim.MaxReceiptTextLength);
        builder.Property(x => x.ReceiptResponse).HasMaxLength(GlucoseClaim.MaxReceiptTextLength);
        builder.HasIndex(x => new { x.MemberId, x.CreatedAt });
    }
}
