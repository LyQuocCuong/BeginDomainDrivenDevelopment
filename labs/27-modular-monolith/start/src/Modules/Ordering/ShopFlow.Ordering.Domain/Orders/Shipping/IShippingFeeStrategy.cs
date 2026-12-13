using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Orders.Shipping;

public enum ShippingZone
{
    Urban,
    Suburban,
    Remote,
}

/// <summary>What a carrier needs to price a parcel: the subtotal AFTER discount, where it goes, who buys.</summary>
public sealed record ShippingRequest(Money Subtotal, ShippingZone Zone, MembershipTier Tier);

public sealed record ShippingQuote(string Carrier, Money Fee, int DeliveryDays);

/// <summary>
/// Lab 22 — STRATEGY: one class per carrier, all interchangeable behind this interface (SF-1801, Logistics).
/// The pricing rules of a carrier are BUSINESS rules agreed with that carrier, so the strategies live in the Domain
/// (pure, no I/O). If a carrier ever prices through its own API, that call becomes a port implemented in
/// Infrastructure — the strategy stays the place where "which carrier" is decided.
/// Adding a carrier = one new class + one DI line (Application.DependencyInjection) — no switch to edit (Open/Closed).
/// </summary>
public interface IShippingFeeStrategy
{
    /// <summary>The stable code clients send ("ecopost") — also the DI key.</summary>
    string Carrier { get; }

    Result<ShippingQuote> Quote(ShippingRequest request);
}

/// <summary>The carrier and zone a customer chose at checkout.</summary>
public sealed record Delivery(IShippingFeeStrategy Carrier, ShippingZone Zone)
{
    /// <summary>What every order got before Lab 22: economy shipping in the city.</summary>
    public static Delivery Standard { get; } = new(new EcoPostShipping(), ShippingZone.Urban);
}

public static class ShippingErrors
{
    public static Error UnknownCarrier(string carrier) =>
        Error.Validation("shipping.unknown_carrier", $"'{carrier}' is not a carrier ShopFlow ships with.");

    public static Error ZoneNotServed(string carrier, ShippingZone zone) =>
        Error.Validation("shipping.zone_not_served", $"{carrier} does not deliver to {zone} addresses.");
}
