using Marmite.Domain.Cooks;
using Marmite.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marmite.Persistence.Cooks;

public sealed class CookConfiguration : IEntityTypeConfiguration<Cook>
{
    public void Configure(EntityTypeBuilder<Cook> builder)
    {
        builder.ToTable("cooks");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(
                id => id.Value,
                value => new CookId(value))
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(x => x.UserId)
            .HasConversion(
                id => id.Value,
                value => new UserId(value))
            .IsRequired();

        // Un compte vendeur correspond à un seul profil vendeur.
        builder.HasIndex(x => x.UserId)
            .IsUnique();

        builder.Property(x => x.BusinessName)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.ActivityType)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.Address)
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(x => x.Latitude)
            .IsRequired();

        builder.Property(x => x.Longitude)
            .IsRequired();

        builder.Property(x => x.RegistrationNumber)
            .HasMaxLength(50);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Ignore(x => x.Location);
        builder.Ignore(x => x.CanSell);
    }
}
