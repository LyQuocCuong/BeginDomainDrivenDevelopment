using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Infrastructure.Persistence.EfCore.Configurations;

/// <summary>
/// The whole Order aggregate in ONE row of the Orders table: root columns, the price quote flattened into columns
/// (complex type) and the lines as a jsonb array (complex collection). One aggregate = one row = loaded and saved
/// together. The domain keeps its private setters and private list — EF reads and writes the backing fields.
/// (Cart shows the other classic mapping: an owned collection in its own CartItems table.)
/// </summary>
internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public const string MarketplaceReferenceIndex = "IX_Orders_MarketplaceReference";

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
        // Lab 26: nullable — orders placed before this lab have no placement time. Indexed with Status for the overdue job.
        order.Property(o => o.PlacedAt);
        order.HasIndex(o => new { o.Status, o.PlacedAt });

        // Lab 37: UNIQUE — the same marketplace order can never be stored twice, whatever the application code does.
        // NULLs (our own shop's orders) do not collide in PostgreSQL.
        order.Property(o => o.MarketplaceReference).HasConversion(ValueObjectMapping.MarketplaceReferenceConverter).HasMaxLength(61);
        order.HasIndex(o => o.MarketplaceReference).IsUnique().HasDatabaseName(MarketplaceReferenceIndex);
        order.Property(o => o.ArchivedAt);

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
            // Lab 24: stacked discounts list every reason ("Platinum member 8% + Promotion … + Coupon … + Coupon …,
            // capped at 50%") — with two 30-character coupon codes that is ~140 characters; 100 was too short.
            price.Property(p => p.DiscountReason).HasColumnName("DiscountReason").HasMaxLength(250);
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

        order.ComplexProperty(o => o.RefundedAmount, m => m.MapMoney("Refunded"));   // Lab 18

        // Lab 18 — optimistic concurrency. PostgreSQL gives every row version a system column `xmin` (the id of the
        // transaction that last wrote it). Mapping a uint shadow property as the row version makes EF Core:
        //   • read xmin with the order,
        //   • write  UPDATE "Orders" SET … WHERE "Id" = @id AND xmin = @originalXmin,
        //   • throw DbUpdateConcurrencyException when 0 rows changed (someone else committed in between).
        // Shadow property: the domain never sees it. No column is added — xmin already exists.
        order.Property<uint>("Version").IsRowVersion();

        order.Ignore(o => o.TotalAmount);
        order.Ignore(o => o.RefundableAmount);
        order.Ignore(o => o.AmountDue);
        order.Ignore(o => o.DomainEvents);   // events are dispatched after the save, never stored here (Outbox: Lab 28)
    }
}
