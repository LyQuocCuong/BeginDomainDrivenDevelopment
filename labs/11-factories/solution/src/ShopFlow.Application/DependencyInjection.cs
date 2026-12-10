using Microsoft.Extensions.DependencyInjection;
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

        services.AddScoped<PlaceOrderHandler>();
        services.AddScoped<CheckoutCartHandler>();
        services.AddScoped<ConfirmPaymentHandler>();
        services.AddScoped<GetOrderHandler>();
        return services;
    }
}
