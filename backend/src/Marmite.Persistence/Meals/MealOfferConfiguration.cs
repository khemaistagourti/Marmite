using Marmite.Domain.Meals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marmite.Persistence.Meals;

public sealed class MealOfferConfiguration
    : IEntityTypeConfiguration<MealOffer>
{
    public void Configure(EntityTypeBuilder<MealOffer> builder)
    {
        builder.ToTable("meal_offers");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(
                id => id.Value,
                value => new MealId(value));

        builder.Property(x => x.CookId)
            .HasConversion(
                id => id.Value,
                value => new Marmite.Domain.Cooks.CookId(value));

        builder.Property(x => x.Type)
            .IsRequired();

        builder.Property(x => x.AvailableQuantity)
            .IsRequired();
    }
}
