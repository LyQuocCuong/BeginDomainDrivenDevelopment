using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Orders;

/// <summary>Lab 24: a coupon either takes a PERCENTAGE off or a fixed AMOUNT off. At most one of each kind per order.</summary>
public enum CouponKind
{
    PercentOff,
    AmountOff,
}

/// <summary>A coupon (value object). Whether — and in which order — it applies is decided by the discount chain.</summary>
public sealed record Coupon
{
    /// <summary>A percentage-off coupon (the only kind before Lab 24).</summary>
    public Coupon(string code, decimal percentOff, Money minimumSubtotal, DateOnly validUntil)
        : this(code, CouponKind.PercentOff, percentOff, null, minimumSubtotal, validUntil)
    {
        if (percentOff is <= 0 or > 50)
            throw new DomainException("A coupon gives between 1% and 50% off.");
    }

    private Coupon(string code, CouponKind kind, decimal percentOff, Money? amountOff, Money minimumSubtotal, DateOnly validUntil)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("A coupon needs a code.");

        Code = code.Trim().ToUpperInvariant();
        Kind = kind;
        PercentOff = percentOff;
        AmountOff = amountOff;
        MinimumSubtotal = minimumSubtotal;
        ValidUntil = validUntil;
    }

    /// <summary>Lab 24: a fixed amount off, e.g. GIAM100K = 100.000 đ off an order of at least 800.000 đ.</summary>
    public static Coupon AmountOffCoupon(string code, Money amountOff, Money minimumSubtotal, DateOnly validUntil)
    {
        if (amountOff.Amount <= 0) throw new DomainException("An amount-off coupon takes a positive amount off.");
        return new Coupon(code, CouponKind.AmountOff, 0m, amountOff, minimumSubtotal, validUntil);
    }

    public string Code { get; }
    public CouponKind Kind { get; }
    public decimal PercentOff { get; }
    public Money? AmountOff { get; }
    public Money MinimumSubtotal { get; }
    public DateOnly ValidUntil { get; }

    public bool IsExpiredOn(DateOnly day) => day > ValidUntil;

    public string Label => $"Coupon {Code}";
}
