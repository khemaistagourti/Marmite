using Marmite.Domain.Cooks;
using Marmite.Domain.Orders;
using Marmite.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marmite.Persistence.Orders;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");

        // BR-411 : la clé est un identifiant technique, jamais le code de remise.
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(
                id => id.Value,
                value => new OrderId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.CustomerId)
            .HasConversion(
                id => id.Value,
                value => new UserId(value))
            .IsRequired();

        builder.Property(x => x.CookId)
            .HasConversion(
                id => id.Value,
                value => new CookId(value))
            .IsRequired();

        builder.HasIndex(x => x.CustomerId);
        builder.HasIndex(x => x.CookId);
        builder.HasIndex(x => x.Status);

        builder.Property(x => x.UnitPrice)
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(x => x.PickupCode)
            .IsRequired()
            .HasMaxLength(6);

        builder.Property(x => x.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.PaymentStatus)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.PaymentReference)
            .HasMaxLength(200);

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.PaidAt);
        builder.Property(x => x.ReadyForPickupAt);
        builder.Property(x => x.ExpiredAt);
        builder.Property(x => x.RefundedAt);
        builder.Property(x => x.CancelledAt);

        builder.Property(x => x.FailedPickupAttempts)
            .IsRequired();

        builder.OwnsOne(
            x => x.Line,
            line =>
            {
                line.Property(x => x.MealId)
                    .HasConversion(
                        id => id.Value,
                        value => new Marmite.Domain.Meals.MealId(value))
                    .IsRequired();

                line.Property(x => x.Quantity)
                    .IsRequired();

                line.Property(x => x.AllocatedQuantity)
                    .IsRequired();

                line.Ignore(x => x.IsFullyAllocated);
            });

        builder.Navigation(x => x.Line).IsRequired();

        // BR-600, BR-602 : journal des événements (collection exposée en lecture seule).
        builder.HasMany(x => x.Events)
            .WithOne()
            .HasForeignKey("OrderId")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Events)
            .HasField("_events")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // BR-711 : jeton de concurrence (colonne système xmin de PostgreSQL).
        builder.Property<uint>("xmin")
            .IsRowVersion()
            .ValueGeneratedOnAddOrUpdate();

        builder.Ignore(x => x.TotalPrice);
        builder.Ignore(x => x.NormalWindowEndsAt);
        builder.Ignore(x => x.LateWindowEndsAt);
    }
}

public sealed class OrderEventConfiguration : IEntityTypeConfiguration<OrderEvent>
{
    public void Configure(EntityTypeBuilder<OrderEvent> builder)
    {
        builder.ToTable("order_events");

        builder.HasKey(x => x.Id);

        // L'identifiant est attribué par le domaine : EF doit insérer, pas mettre à jour.
        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property<OrderId>("OrderId")
            .HasConversion(
                id => id.Value,
                value => new OrderId(value))
            .IsRequired();

        builder.HasIndex("OrderId");

        builder.Property(x => x.Type)
            .HasMaxLength(60)
            .IsRequired();

        builder.Property(x => x.At)
            .IsRequired();

        builder.Property(x => x.Actor)
            .HasMaxLength(150)
            .IsRequired();
    }
}
