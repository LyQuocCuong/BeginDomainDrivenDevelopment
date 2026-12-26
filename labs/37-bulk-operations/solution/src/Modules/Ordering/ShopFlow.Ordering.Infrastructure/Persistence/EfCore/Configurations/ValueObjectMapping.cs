using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Infrastructure.Persistence.EfCore.Configurations;

/// <summary>How value objects become columns. Written once, reused by every aggregate configuration.</summary>
internal static class ValueObjectMapping
{
    // Single-value value objects → one column, through a converter that calls the VO's own constructor
    // (so a corrupted row fails loudly instead of creating an invalid object).
    public static readonly ValueConverter<Sku, string> SkuConverter = new(s => s.Value, value => new Sku(value));
    public static readonly ValueConverter<Quantity, int> QuantityConverter = new(q => q.Value, value => new Quantity(value));
    public static readonly ValueConverter<Email, string> EmailConverter = new(e => e.Value, value => new Email(value));
    public static readonly ValueConverter<Currency, string> CurrencyConverter = new(c => c.Code, code => Currency.FromCode(code));
    public static readonly ValueConverter<MarketplaceReference?, string?> MarketplaceReferenceConverter =
        new(r => r!.ToString(), value => MarketplaceReference.Parse(value!));   // Lab 37 — EF never hands a NULL to a converter

    /// <summary>
    /// Money = a COMPLEX TYPE: two columns (amount + currency), no key, no identity — exactly a value object.
    /// (As an owned ENTITY it would get a hidden key, and the same Money instance reused by a new OrderLine
    ///  would look like an entity "moving" to another owner — EF Core refuses that.)
    /// </summary>
    public static void MapMoney(this ComplexPropertyBuilder money, string prefix)
    {
        money.Property(nameof(Money.Amount)).HasColumnName($"{prefix}Amount").HasPrecision(18, 2);
        money.Property(nameof(Money.Currency)).HasColumnName($"{prefix}Currency").HasMaxLength(3)
            .HasConversion(CurrencyConverter);
    }
}
