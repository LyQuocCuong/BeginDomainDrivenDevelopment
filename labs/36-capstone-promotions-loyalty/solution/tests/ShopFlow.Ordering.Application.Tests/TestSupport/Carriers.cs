using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Ordering.Application.Orders;

namespace ShopFlow.Ordering.Application.Tests.TestSupport;

/// <summary>The carrier factory exactly as production wires it (keyed strategies from AddOrderingApplication()).</summary>
public static class Carriers
{
    private static readonly ServiceProvider Services = new ServiceCollection().AddOrderingApplication().BuildServiceProvider();

    public static ShippingCarriers AsRegistered() => Services.GetRequiredService<ShippingCarriers>();
}
