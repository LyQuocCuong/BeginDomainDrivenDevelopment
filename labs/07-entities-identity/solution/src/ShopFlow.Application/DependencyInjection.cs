using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Application.Ordering;

namespace ShopFlow.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<PlaceOrderHandler>();
        services.AddScoped<ConfirmPaymentHandler>();
        services.AddScoped<GetOrderHandler>();
        return services;
    }
}
