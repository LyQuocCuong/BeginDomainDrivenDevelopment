using ShopFlow.Domain.Common;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Customers;

/// <summary>
/// Lab 22 — the membership tiers and what each one ENTITLES the customer to (SF-1802, Marketing). Before this lab the
/// tier was an <c>enum</c> and the benefits were <c>switch</c>es in PricingService and Customer; now the benefits live
/// ON the value, so adding Platinum is one line here and nothing else.
/// </summary>
public sealed class MembershipTier : Enumeration<MembershipTier>
{
    public static readonly MembershipTier Regular = new(0, nameof(Regular), discountRate: 0m, freeShippingFrom: 500_000m, pointsMultiplier: 1);
    public static readonly MembershipTier Silver = new(1, nameof(Silver), discountRate: 0.03m, freeShippingFrom: 500_000m, pointsMultiplier: 1);
    public static readonly MembershipTier Gold = new(2, nameof(Gold), discountRate: 0.05m, freeShippingFrom: 500_000m, pointsMultiplier: 2);
    // TODO Lab 22 (SF-1802): Marketing launches PLATINUM — 8% off, economy shipping always free, points ×3.
    //   With an enumeration class that is ONE line here; nothing else in the Domain should need to change for it.

    private MembershipTier(int value, string name, decimal discountRate, decimal freeShippingFrom, int pointsMultiplier)
        : base(value, name)
    {
        DiscountRate = discountRate;
        FreeStandardShippingFrom = Money.Vnd(freeShippingFrom);
        PointsMultiplier = pointsMultiplier;
    }

    /// <summary>Member discount on the subtotal (does not stack with a coupon — PricingService keeps the better one).</summary>
    public decimal DiscountRate { get; }

    /// <summary>Standard (economy) shipping is free from this discounted subtotal on. Platinum: always.</summary>
    public Money FreeStandardShippingFrom { get; }

    /// <summary>Loyalty points per 10.000 đ paid. TODO Lab 22: Customer.EarnPointsFor does not use it yet.</summary>
    public int PointsMultiplier { get; }

    public bool HasDiscount => DiscountRate > 0m;

    /// <summary>The reason shown on the invoice, e.g. "Gold member 5%".</summary>
    public string DiscountLabel => $"{Name} member {DiscountRate * 100:0.##}%";
}
