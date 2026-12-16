using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Domain.Orders.Shipping;

namespace ShopFlow.Ordering.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddOrderingApplication(this IServiceCollection services)
    {
        // Domain services are stateless → one instance is enough.
        services.AddSingleton<PricingService>();
        services.AddSingleton<UnpaidOrdersPolicy>();

        // Lab 22: one STRATEGY per carrier, keyed by the code clients send. A new carrier = a new class + one line here
        // (UseCaseConventionTests fails if a strategy of the Domain is not registered).
        services.AddKeyedSingleton<IShippingFeeStrategy, EcoPostShipping>(EcoPostShipping.Code);
        services.AddKeyedSingleton<IShippingFeeStrategy, FastLaneShipping>(FastLaneShipping.Code);
        services.AddKeyedSingleton<IShippingFeeStrategy, CityNowShipping>(CityNowShipping.Code);
        services.AddSingleton<ShippingCarriers>();

        // Lab 28: domain events → integration events, handed to the outbox by the unit of work (scoped: it uses the clock).
        // Lab 29: Wolverine's outbox.
        services.AddScoped<OrderingIntegrationEvents>();

        // Lab 27: dispatcher, pipeline and event plumbing are shared by every module (BuildingBlocks, registered once).
        services.AddBuildingBlocks();

        // Lab 14: every command, query, domain-event and integration-event handler of THIS module.
        services.AddHandlersFrom(typeof(DependencyInjection).Assembly);
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);   // Scoped by default (FluentValidation docs advise against Singleton)
        return services;
    }
}
