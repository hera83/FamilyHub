using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class GoogleAccountConfiguration : IEntityTypeConfiguration<GoogleAccount>
{
    public void Configure(EntityTypeBuilder<GoogleAccount> builder)
    {
        builder.Property(x => x.GoogleUserId).HasMaxLength(GoogleAccount.MaxGoogleUserIdLength);
        builder.Property(x => x.Email).HasMaxLength(GoogleAccount.MaxEmailLength);
        builder.Property(x => x.ProtectedRefreshToken).HasMaxLength(GoogleAccount.MaxProtectedRefreshTokenLength);
        builder.HasIndex(x => x.GoogleUserId).IsUnique();
    }
}
