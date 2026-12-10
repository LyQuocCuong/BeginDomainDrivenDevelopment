using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Domain.Ordering;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IOrderRepository, InMemoryOrderRepository>();
        return services;
    }
}
