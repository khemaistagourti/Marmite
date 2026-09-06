using Marmite.Domain.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marmite.Persistence.Orders;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");

        builder.HasKey(x => x.PickupCode);

        builder.Property(x => x.PickupCode)
            .IsRequired()
            .HasMaxLength(6);

        builder.Property(x => x.Status)
            .IsRequired();
        builder.Property(x => x.PaymentStatus)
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
            });
        builder.Property(x => x.RefundedAt);
    }
}
