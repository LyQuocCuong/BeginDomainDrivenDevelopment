using ShopFlow.Domain.Common;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Ordering;

/// <summary>A percentage-off coupon (value object). Whether it applies to a given order is decided by PricingService.</summary>
public sealed record Coupon
{
    public Coupon(string code, decimal percentOff, Money minimumSubtotal, DateOnly validUntil)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("A coupon needs a code.");
        if (percentOff is <= 0 or > 50)
            throw new DomainException("A coupon gives between 1% and 50% off.");

        Code = code.Trim().ToUpperInvariant();
        PercentOff = percentOff;
        MinimumSubtotal = minimumSubtotal;
        ValidUntil = validUntil;
    }

    public string Code { get; }
    public decimal PercentOff { get; }
    public Money MinimumSubtotal { get; }
    public DateOnly ValidUntil { get; }

    public bool IsExpiredOn(DateOnly day) => day > ValidUntil;
}
