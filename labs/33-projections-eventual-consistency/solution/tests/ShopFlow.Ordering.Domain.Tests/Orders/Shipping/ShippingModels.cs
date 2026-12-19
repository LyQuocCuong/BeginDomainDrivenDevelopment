using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders.Shipping;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Tests.Orders.Shipping;

/// <summary>One way to answer "what does this parcel cost with that carrier?" — so both designs share one contract test.</summary>
public interface IShippingCalculator
{
    Result<ShippingQuote> Quote(string carrier, ShippingRequest request);
}

/// <summary>
/// (1) BEFORE Lab 22 — the if/else design: every question about a carrier is a switch on its code. Four of them:
/// IsKnown, Serves, Fee, Days. A new carrier means editing all four (and the validator, and the docs…).
/// </summary>
public sealed class SwitchShipping : IShippingCalculator
{
    public Result<ShippingQuote> Quote(string carrier, ShippingRequest r)
    {
        if (!IsKnown(carrier)) return ShippingErrors.UnknownCarrier(carrier);
        if (!Serves(carrier, r.Zone)) return ShippingErrors.ZoneNotServed(carrier, r.Zone);
        return new ShippingQuote(carrier, Fee(carrier, r), Days(carrier, r.Zone));
    }

    private static bool IsKnown(string carrier) => carrier switch
    {
        "ecopost" or "fastlane" or "citynow" => true,
        _ => false,
    };

    private static bool Serves(string carrier, ShippingZone zone) => carrier switch
    {
        "citynow" => zone == ShippingZone.Urban,
        _ => true,
    };

    private static Money Fee(string carrier, ShippingRequest r) => carrier switch
    {
        "ecopost" when r.Subtotal >= r.Tier.FreeStandardShippingFrom => Money.Zero(r.Subtotal.Currency),
        "ecopost" => Money.Vnd(r.Zone == ShippingZone.Remote ? 45_000m : 30_000m),
        "fastlane" => Money.Vnd(r.Zone switch { ShippingZone.Urban => 50_000m, ShippingZone.Suburban => 60_000m, _ => 90_000m })
                      * (r.Tier >= MembershipTier.Gold ? 0.5m : 1m),
        "citynow" => Money.Vnd(70_000m),
        _ => throw new ArgumentOutOfRangeException(nameof(carrier)),
    };

    private static int Days(string carrier, ShippingZone zone) => carrier switch
    {
        "ecopost" => zone switch { ShippingZone.Urban => 3, ShippingZone.Suburban => 4, _ => 6 },
        "fastlane" => zone switch { ShippingZone.Urban => 1, ShippingZone.Suburban => 2, _ => 3 },
        "citynow" => 0,
        _ => throw new ArgumentOutOfRangeException(nameof(carrier)),
    };
}

/// <summary>(2) Lab 22 — STRATEGY: find the carrier's class by its code (production does this with keyed DI).</summary>
public sealed class StrategyShipping : IShippingCalculator
{
    /// <summary>Every strategy that exists in the Domain — a new carrier class shows up here without editing this file.</summary>
    public static IReadOnlyList<IShippingFeeStrategy> All { get; } =
        typeof(IShippingFeeStrategy).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IShippingFeeStrategy).IsAssignableFrom(t))
            .Select(t => (IShippingFeeStrategy)Activator.CreateInstance(t)!)
            .ToList();

    private readonly Dictionary<string, IShippingFeeStrategy> _byCode = All.ToDictionary(s => s.Carrier);

    public Result<ShippingQuote> Quote(string carrier, ShippingRequest request) =>
        _byCode.TryGetValue(carrier, out var strategy) ? strategy.Quote(request) : ShippingErrors.UnknownCarrier(carrier);
}
