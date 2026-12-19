using Microsoft.Extensions.DependencyInjection;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Orders.Shipping;

namespace ShopFlow.Ordering.Application.Orders;

/// <summary>
/// Lab 22 — the FACTORY that picks a shipping strategy by the code the client sent. The strategies are registered as
/// KEYED services (one per carrier, see <see cref="DependencyInjection"/>), so this is the only place that knows how a
/// carrier is found — handlers just ask for a <see cref="Delivery"/>.
/// An unknown carrier is an expected refusal (<c>shipping.unknown_carrier</c>, 400), never an exception.
/// </summary>
public sealed class ShippingCarriers(IServiceProvider services)
{
    public Result<Delivery> Choose(string? carrier, string? zone)
    {
        if (carrier is null && zone is null) return Delivery.Standard;

        var code = carrier ?? EcoPostShipping.Code;
        var strategy = services.GetKeyedService<IShippingFeeStrategy>(code.Trim().ToLowerInvariant());
        if (strategy is null) return ShippingErrors.UnknownCarrier(code);

        return new Delivery(strategy, zone is null ? ShippingZone.Urban : Enum.Parse<ShippingZone>(zone, ignoreCase: true));
    }

    /// <summary>Used by the validator: "remote" is a zone, "5" or "moon" is not.</summary>
    public static bool IsZone(string zone) =>
        Enum.TryParse<ShippingZone>(zone, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed) && !int.TryParse(zone, out _);
}
