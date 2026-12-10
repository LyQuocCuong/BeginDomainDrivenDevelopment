using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Application.Common;
using ShopFlow.Application.Customers;
using ShopFlow.Application.Ordering;
using ShopFlow.Domain.Ordering;

namespace ShopFlow.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Domain services are stateless → one instance is enough.
        services.AddSingleton<PricingService>();
        services.AddSingleton<UnpaidOrdersPolicy>();

        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
        services.AddScoped<IDomainEventHandler<OrderPlaced>, SendOrderConfirmationWhenOrderPlaced>();
        services.AddScoped<IDomainEventHandler<OrderPlaced>, ClearCartWhenOrderPlaced>();
        services.AddScoped<IDomainEventHandler<OrderPaid>, AwardLoyaltyPointsWhenOrderPaid>();

        services.AddScoped<PlaceOrderHandler>();
        services.AddScoped<CheckoutCartHandler>();
        services.AddScoped<ConfirmPaymentHandler>();
        services.AddScoped<GetOrderHandler>();
        return services;
    }
}
