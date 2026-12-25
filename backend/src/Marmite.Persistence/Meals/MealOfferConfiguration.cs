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
                value => new MealId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.CookId)
            .HasConversion(
                id => id.Value,
                value => new Marmite.Domain.Cooks.CookId(value));

        builder.HasIndex(x => x.CookId);

        builder.Property(x => x.Type)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.Title)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(x => x.StorageInfo)
            .HasMaxLength(500);

        builder.Property(x => x.IsWithdrawn)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.PickupFrom);
        builder.Property(x => x.PickupUntil);

        // BR-691 : point de retrait (objet-valeur, colonnes dans la table).
        builder.OwnsOne(
            x => x.PickupPoint,
            point =>
            {
                point.Property(p => p.Label).HasMaxLength(150);
                point.Property(p => p.Address).HasMaxLength(300);
                point.Property(p => p.Latitude);
                point.Property(p => p.Longitude);
                point.Ignore(p => p.Location);
            });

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
        builder.Ignore(x => x.Allergens);
        builder.Ignore(x => x.IsOrderable);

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

        builder.Property<HashSet<int>>("_allergens")
            .HasColumnName("Allergens")
            .HasConversion(
                value => value.ToArray(),
                value => value.ToHashSet())
            .HasColumnType("integer[]")
            .Metadata.SetValueComparer(hashSetComparer);
    }
}
