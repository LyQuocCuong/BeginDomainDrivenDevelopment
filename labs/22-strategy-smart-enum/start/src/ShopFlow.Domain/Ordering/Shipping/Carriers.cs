using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Ordering.Shipping;

/// <summary>Economy: every zone, cheap, free from the tier's threshold (500.000 đ; Platinum always).</summary>
public sealed class EcoPostShipping : IShippingFeeStrategy
{
    public const string Code = "ecopost";
    public string Carrier => Code;

    public Result<ShippingQuote> Quote(ShippingRequest request)
    {
        var fee = request.Zone == ShippingZone.Remote ? Money.Vnd(45_000m) : Money.Vnd(30_000m);
        if (request.Subtotal >= request.Tier.FreeStandardShippingFrom) fee = Money.Zero(request.Subtotal.Currency);

        var days = request.Zone switch { ShippingZone.Urban => 3, ShippingZone.Suburban => 4, _ => 6 };
        return new ShippingQuote(Code, fee, days);
    }
}

/// <summary>Express: every zone, never free, half price for Gold members and above.</summary>
public sealed class FastLaneShipping : IShippingFeeStrategy
{
    public const string Code = "fastlane";
    public string Carrier => Code;

    // TODO Lab 22 (rate card in tests/…/Shipping/ShippingFeeContractTests.cs):
    //   fee Urban 50.000 · Suburban 60.000 · Remote 90.000; half price when request.Tier >= MembershipTier.Gold;
    //   days Urban 1 · Suburban 2 · Remote 3.
    public Result<ShippingQuote> Quote(ShippingRequest request) =>
        throw new NotImplementedException("TODO Lab 22: FastLaneShipping");
}

/// <summary>Same day, by motorbike: city addresses only.</summary>
public sealed class CityNowShipping : IShippingFeeStrategy
{
    public const string Code = "citynow";
    public string Carrier => Code;

    // TODO Lab 22: Urban only → 70.000 đ, delivered the same day (0 days);
    //   any other zone → ShippingErrors.ZoneNotServed(Code, request.Zone) (an expected refusal, not an exception).
    public Result<ShippingQuote> Quote(ShippingRequest request) =>
        throw new NotImplementedException("TODO Lab 22: CityNowShipping");
}
