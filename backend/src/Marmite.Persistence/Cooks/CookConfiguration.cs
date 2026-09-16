using Marmite.Domain.Cooks;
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
            .IsRequired();

        builder.Property(x => x.Status)
            .IsRequired();
    }
}
