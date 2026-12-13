using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Application.Abstractions;
using ShopFlow.Application.Notifications;
using ShopFlow.Application.Payments;
using ShopFlow.Application.Ordering;
using ShopFlow.Application.Promotions;
using ShopFlow.Domain.Carts;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;
using ShopFlow.Infrastructure.Catalog;
using ShopFlow.Infrastructure.Notifications;
using ShopFlow.Infrastructure.Payments;
using ShopFlow.Infrastructure.Persistence;
using ShopFlow.Infrastructure.Persistence.EfCore;

namespace ShopFlow.Infrastructure;

public static class DependencyInjection
{
    /// <param name="connectionString">
    /// PostgreSQL connection string → EF Core repositories (Lab 16). Null → the in-memory adapters of Lab 05–15
    /// (fast unit tests). Swapping adapters needs no change in Domain or Application: that is the point of ports.
    /// </param>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string? connectionString = null)
    {
        if (connectionString is null)
        {
            services.AddSingleton<InMemoryOrderRepository>();
            services.AddSingleton(InMemoryCustomerRepository.WithDemoCustomers());
            services.AddSingleton<InMemoryCartRepository>();
            services.AddSingleton<IOrderRepository>(sp => sp.GetRequiredService<InMemoryOrderRepository>());
            services.AddSingleton<ICustomerRepository>(sp => sp.GetRequiredService<InMemoryCustomerRepository>());
            services.AddSingleton<ICartRepository>(sp => sp.GetRequiredService<InMemoryCartRepository>());
            services.AddScoped<IUnitOfWork, InMemoryUnitOfWork>();
            services.AddSingleton<IOrderReadModel, InMemoryOrderReadModel>();
            services.AddSingleton<ICustomerReadModel, InMemoryCustomerReadModel>();
        }
        else
        {
            // Scoped (the default of AddDbContext): one DbContext per request, shared by every repository AND the unit
            // of work of that request — that sharing is what makes one SaveChanges commit everything.
            services.AddDbContext<ShopFlowDbContext>(options => options.UseNpgsql(connectionString));
            services.AddScoped<IUnitOfWork, EfUnitOfWork>();
            services.AddScoped<IOrderReadModel, EfOrderReadModel>();   // Lab 17: the read side
            services.AddScoped<ICustomerReadModel, EfCustomerReadModel>();   // Lab 23: selection by specification
            services.AddScoped<IOrderRepository, EfOrderRepository>();
            services.AddScoped<ICustomerRepository, EfCustomerRepository>();
            services.AddScoped<ICartRepository, EfCartRepository>();
        }

        // Reference data and outside services stay in memory for now (coupons → Promotions, prices → Catalog: Module 4).
        services.AddSingleton<ICouponRepository>(InMemoryCouponRepository.WithDemoCoupons());
        services.AddSingleton<ICatalogPrices, InMemoryCatalogPrices>();
        services.AddSingleton<InMemoryPaymentGateway>();
        services.AddSingleton<IPaymentGateway>(sp => sp.GetRequiredService<InMemoryPaymentGateway>());
        services.AddSingleton<InMemoryEmailSender>();
        services.AddSingleton<IEmailSender>(sp => sp.GetRequiredService<InMemoryEmailSender>());
        services.AddSingleton(TimeProvider.System);

        // Lab 25: cross-cutting concerns as DECORATORS around ports (Scrutor). Each Decorate wraps what is registered
        // so far, keeping its lifetime → the LAST call is the OUTERMOST layer. Domain, handlers and adapters unchanged.
        services.AddSingleton(CatalogCacheOptions.Default);
        services.AddSingleton(PaymentRetryOptions.Default);
        services.Decorate<ICatalogPrices, CachedCatalogPrices>();          // Cached(catalog) — reference data only
        // TODO Lab 25: ops want ONE log line per ATTEMPT (a flaky provider must be visible even when the refund finally
        //  succeeds). Which Decorate call has to come first? Test: Every_attempt_is_logged_because_logging_sits_inside_retry.
        services.Decorate<IPaymentGateway, RetryingPaymentGateway>();
        services.Decorate<IPaymentGateway, LoggingPaymentGateway>();
        // Aggregate repositories are deliberately NOT decorated with a cache (DecoratorRegistrationTests).
        return services;
    }
}
