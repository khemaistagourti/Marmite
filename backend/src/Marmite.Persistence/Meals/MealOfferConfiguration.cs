using Marmite.Domain.Meals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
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

        builder.Property(x => x.Price)
    .HasPrecision(10, 2)
    .IsRequired();

        builder.Property<uint>("xmin")
    .IsRowVersion()
    .ValueGeneratedOnAddOrUpdate();

        builder.Ignore(x => x.ProvidedContainers);
        builder.Ignore(x => x.ProvidedUtensils);

        var hashSetComparer = new ValueComparer<HashSet<int>>(
            (left, right) =>
                left != null &&
                right != null &&
                left.SetEquals(right),

            value =>
                value.Aggregate(
                    0,
                    (hash, item) =>
                        HashCode.Combine(hash, item.GetHashCode())),

            value => value.ToHashSet());

        builder.Property<HashSet<int>>("_providedContainers")
            .HasColumnName("ProvidedContainers")
            .HasConversion(
                value => value.ToArray(),
                value => value.ToHashSet())
            .HasColumnType("integer[]")
            .Metadata.SetValueComparer(hashSetComparer);

        builder.Property<HashSet<int>>("_providedUtensils")
            .HasColumnName("ProvidedUtensils")
            .HasConversion(
                value => value.ToArray(),
                value => value.ToHashSet())
            .HasColumnType("integer[]")
            .Metadata.SetValueComparer(hashSetComparer);
    }
}
