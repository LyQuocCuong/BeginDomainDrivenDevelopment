using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Orders.Shipping;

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

    public Result<ShippingQuote> Quote(ShippingRequest request)
    {
        var fee = request.Zone switch
        {
            ShippingZone.Urban => Money.Vnd(50_000m),
            ShippingZone.Suburban => Money.Vnd(60_000m),
            _ => Money.Vnd(90_000m),
        };
        if (request.Tier >= MembershipTier.Gold) fee *= 0.5m;   // the smart enum is ORDERED: Gold, Platinum

        var days = request.Zone switch { ShippingZone.Urban => 1, ShippingZone.Suburban => 2, _ => 3 };
        return new ShippingQuote(Code, fee, days);
    }
}

/// <summary>Same day, by motorbike: city addresses only.</summary>
public sealed class CityNowShipping : IShippingFeeStrategy
{
    public const string Code = "citynow";
    public string Carrier => Code;

    public Result<ShippingQuote> Quote(ShippingRequest request) =>
        request.Zone == ShippingZone.Urban
            ? new ShippingQuote(Code, Money.Vnd(70_000m), DeliveryDays: 0)
            : ShippingErrors.ZoneNotServed(Code, request.Zone);
}
