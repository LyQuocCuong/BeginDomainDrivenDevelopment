using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;

namespace ShopFlow.Infrastructure.Persistence.EfCore.Configurations;

/// <summary>
/// The whole Order aggregate in ONE row of the Orders table: root columns, the price quote flattened into columns
/// (complex type) and the lines as a jsonb array (complex collection). One aggregate = one row = loaded and saved
/// together. The domain keeps its private setters and private list — EF reads and writes the backing fields.
/// (Cart shows the other classic mapping: an owned collection in its own CartItems table.)
/// </summary>
internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> order)
    {
        order.ToTable("Orders");
        order.HasKey(o => o.Id);
        order.Property(o => o.Id).HasConversion(id => id.Value, value => new OrderId(value)).ValueGeneratedNever();
        order.Property(o => o.CustomerId).HasConversion(id => id.Value, value => new CustomerId(value));
        order.HasIndex(o => o.CustomerId);
        order.Property(o => o.CustomerEmail).HasConversion(ValueObjectMapping.EmailConverter).HasMaxLength(254);
        order.Property(o => o.Currency).HasConversion(ValueObjectMapping.CurrencyConverter).HasMaxLength(3);
        order.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);

        // PriceQuote is a value object → an OPTIONAL COMPLEX TYPE (EF Core 10): columns in the Orders table, all NULL
        // while the order is a draft.
        order.ComplexProperty(o => o.Price, price =>
        {
            // Nested Money values make every column nullable, so EF adds a hidden "price exists" column to tell
            // "no quote" from "a quote" (EF Core 10 asks for it explicitly).
            price.HasDiscriminator();
            price.ComplexProperty(p => p.Subtotal, m => m.MapMoney("Subtotal"));
            price.ComplexProperty(p => p.Discount, m => m.MapMoney("Discount"));
            price.ComplexProperty(p => p.ShippingFee, m => m.MapMoney("ShippingFee"));
            price.Property(p => p.DiscountReason).HasColumnName("DiscountReason").HasMaxLength(100);
        });

        // OrderLine is a value object with no identity → a COMPLEX COLLECTION stored as one jsonb column (EF Core 10).
        // Loaded and saved with the root, always; replaced wholesale when a line changes — exactly aggregate semantics.
        // Mapped through the private field _lines: a complex collection must be an IList<T>, and the public
        // IReadOnlyCollection view stays read-only for domain callers.
        order.Ignore(o => o.Lines);
        order.ComplexCollection<List<OrderLine>, OrderLine>("_lines", line =>
        {
            line.ToJson("Lines");
            line.Property(l => l.Sku).HasConversion(ValueObjectMapping.SkuConverter);
            line.Property(l => l.Quantity).HasConversion(ValueObjectMapping.QuantityConverter);
            var unitPrice = line.ComplexProperty(l => l.UnitPrice);
            unitPrice.Property(m => m.Amount);   // get-only properties are mapped only when named explicitly
            unitPrice.Property(m => m.Currency).HasConversion(ValueObjectMapping.CurrencyConverter);
        });

        order.Ignore(o => o.TotalAmount);
        order.Ignore(o => o.AmountDue);
        order.Ignore(o => o.DomainEvents);   // events are dispatched after the save, never stored here (Outbox: Lab 28)
    }
}
