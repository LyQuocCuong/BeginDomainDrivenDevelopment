using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Domain.Carts;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;
using ShopFlow.Infrastructure.Catalog;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IOrderRepository, InMemoryOrderRepository>();
        services.AddSingleton<ICustomerRepository>(InMemoryCustomerRepository.WithDemoCustomers());
        services.AddSingleton<ICouponRepository>(InMemoryCouponRepository.WithDemoCoupons());
        services.AddSingleton<ICartRepository, InMemoryCartRepository>();
        services.AddSingleton<ICatalogPrices, InMemoryCatalogPrices>();
        services.AddSingleton(TimeProvider.System);
        return services;
    }
}
