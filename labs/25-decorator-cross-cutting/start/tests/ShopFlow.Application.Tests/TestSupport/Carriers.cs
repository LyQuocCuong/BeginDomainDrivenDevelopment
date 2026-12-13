using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Application.Ordering;

namespace ShopFlow.Application.Tests.TestSupport;

/// <summary>The carrier factory exactly as production wires it (keyed strategies from AddApplication()).</summary>
public static class Carriers
{
    private static readonly ServiceProvider Services = new ServiceCollection().AddApplication().BuildServiceProvider();

    public static ShippingCarriers AsRegistered() => Services.GetRequiredService<ShippingCarriers>();
}
