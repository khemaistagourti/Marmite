using Marmite.Domain.Meals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marmite.Persistence.Meals;

public sealed class MealPortionConfiguration
    : IEntityTypeConfiguration<MealPortion>
{
    public void Configure(
        EntityTypeBuilder<MealPortion> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(
                id => id.Value,
                value => new MealPortionId(value));

        builder.Property(x => x.OfferId)
            .HasConversion(
                id => id.Value,
                value => new MealId(value));

        builder.Property(x => x.Status)
            .HasConversion<int>();

        builder.HasOne(x => x.Offer)
            .WithMany()
            .HasForeignKey(x => x.OfferId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
