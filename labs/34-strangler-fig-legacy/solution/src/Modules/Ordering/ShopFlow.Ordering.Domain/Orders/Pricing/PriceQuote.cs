using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Orders;

/// <summary>What the customer has to pay for an order, and why. Produced by <see cref="PricingService"/>.</summary>
public sealed record PriceQuote
{
    public PriceQuote(Money subtotal, Money discount, Money shippingFee, string? discountReason)
    {
        if (discount > subtotal)
            throw new DomainException("A discount cannot be larger than the subtotal.");

        Subtotal = subtotal;
        Discount = discount;
        ShippingFee = shippingFee;
        DiscountReason = discountReason;
    }

    // Lab 16 — persistence concession (see OrderLine): EF Core materialises the complex Money values itself.
    private PriceQuote() { Subtotal = Discount = ShippingFee = null!; }

    public Money Subtotal { get; }
    public Money Discount { get; }
    public Money ShippingFee { get; }
    public string? DiscountReason { get; }
    public Money Total => Subtotal - Discount + ShippingFee;

    /// <summary>List price: no discount, no shipping fee (internal orders, tests).</summary>
    public static PriceQuote AtListPrice(Money subtotal) =>
        new(subtotal, Money.Zero(subtotal.Currency), Money.Zero(subtotal.Currency), null);
}
