using ShopFlow.Ordering.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ShopFlow.Ordering.Application;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Application.Notifications;
using ShopFlow.Ordering.Application.Payments;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Application.Orders.Marketplace;
using ShopFlow.Ordering.Application.Promotions;
using ShopFlow.Ordering.Domain.Carts;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Domain.Orders.Promotions;
using ShopFlow.Ordering.Infrastructure.Catalog;
using ShopFlow.Ordering.Infrastructure.Notifications;
using ShopFlow.Ordering.Infrastructure.Messaging;
using ShopFlow.Ordering.Infrastructure.Payments;
using ShopFlow.Ordering.Infrastructure.Payments.SaoPay;
using ShopFlow.Ordering.Infrastructure.Payments.ViXanh;
using ShopFlow.Ordering.Infrastructure.Persistence;
using ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

namespace ShopFlow.Ordering.Infrastructure;

public static class DependencyInjection
{
    /// <param name="connectionString">
    /// PostgreSQL connection string → EF Core repositories (Lab 16). Null → the in-memory adapters of Lab 05–15
    /// (fast unit tests). Swapping adapters needs no change in Domain or Application: that is the point of ports.
    /// </param>
    public static IServiceCollection AddOrderingInfrastructure(
        this IServiceCollection services, string? connectionString = null, PaymentProviderOptions? payments = null)
    {
        if (connectionString is null)
        {
            services.AddSingleton<InMemoryOrderRepository>();
            services.AddSingleton(InMemoryCustomerRepository.WithDemoCustomers());
            services.AddSingleton<InMemoryCartRepository>();
            services.AddSingleton(InMemoryPromotionRepository.WithDemoPromotions());   // Lab 36
            services.AddSingleton<IPromotionRepository>(sp => sp.GetRequiredService<InMemoryPromotionRepository>());
            services.AddSingleton<IPromotionReadModel>(sp => sp.GetRequiredService<InMemoryPromotionRepository>());
            services.AddSingleton<IOrderRepository>(sp => sp.GetRequiredService<InMemoryOrderRepository>());
            services.AddSingleton<ICustomerRepository>(sp => sp.GetRequiredService<InMemoryCustomerRepository>());
            services.AddSingleton<ICartRepository>(sp => sp.GetRequiredService<InMemoryCartRepository>());
            services.AddScoped<IUnitOfWork, InMemoryUnitOfWork>();
            services.AddSingleton<InMemoryIntegrationEventLog>();
            services.AddSingleton<IOrderReadModel, InMemoryOrderReadModel>();
            services.AddSingleton<IOrderArchive, InMemoryOrderArchive>();   // Lab 37
            services.AddSingleton<IMarketplaceImports, InMemoryMarketplaceImports>();
            services.AddSingleton<ICustomerReadModel, InMemoryCustomerReadModel>();
        }
        else
        {
            // Scoped (the default of AddDbContext): one DbContext per request, shared by every repository AND the unit
            // of work of that request — that sharing is what makes one SaveChanges commit everything.
            services.AddDbContext<OrderingDbContext>(options => OrderingDbContext.Configure(options, connectionString));
            services.AddScoped<IUnitOfWork, EfUnitOfWork>();
            services.AddScoped<IOrderReadModel, EfOrderReadModel>();   // Lab 17: the read side
            services.AddScoped<ICustomerReadModel, EfCustomerReadModel>();   // Lab 23: selection by specification
            services.AddScoped<IOrderRepository, EfOrderRepository>();
            services.AddScoped<IOrderArchive, EfOrderArchive>();   // Lab 37: set-based
            services.AddScoped<IMarketplaceImports, EfMarketplaceImports>();
            services.AddScoped<ICustomerRepository, EfCustomerRepository>();
            services.AddScoped<ICartRepository, EfCartRepository>();
            services.AddScoped<IPromotionRepository, EfPromotionRepository>();   // Lab 36: the promotions store
            services.AddScoped<IPromotionReadModel, EfPromotionReadModel>();
        }

        // Lab 29: integration events go through Wolverine's outbox (EfUnitOfWork needs IDbContextOutbox, registered by
        // UseWolverine + UseEntityFrameworkCoreTransactions). Routes: OrderingMessaging.PublishOrderingEvents.

        // Reference data and outside services stay in memory for now (coupons → Promotions).
        services.AddSingleton<ICouponRepository>(InMemoryCouponRepository.WithDemoCoupons());
        // Lab 27: prices come from the Catalog MODULE, through its public contract (ICatalogModule, registered by the
        // Bootstrapper with AddCatalogModule). This adapter only translates; it never reads the Catalog's storage.
        services.AddSingleton<ICatalogPrices, CatalogModulePrices>();
        AddPaymentProviders(services, payments ?? new PaymentProviderOptions());
        services.AddSingleton<InMemoryEmailSender>();
        services.AddSingleton<IEmailSender>(sp => sp.GetRequiredService<InMemoryEmailSender>());
        services.TryAddSingleton(TimeProvider.System);

        // Lab 25: cross-cutting concerns as DECORATORS around ports (Scrutor). Each Decorate wraps what is registered
        // so far, keeping its lifetime → the LAST call is the OUTERMOST layer. Domain, handlers and adapters unchanged.
        services.AddSingleton(CatalogCacheOptions.Default);
        services.AddSingleton(PaymentRetryOptions.Default);
        services.Decorate<ICatalogPrices, CachedCatalogPrices>();          // Cached(catalog) — reference data only
        services.Decorate<IPaymentGateway, LoggingPaymentGateway>();       // inner: one log line per ATTEMPT
        services.Decorate<IPaymentGateway, RetryingPaymentGateway>();      // outer: Retrying(Logging(provider))
        // Aggregate repositories are deliberately NOT decorated with a cache (DecoratorRegistrationTests).
        return services;
    }

    /// <summary>
    /// Lab 30: one Anti-Corruption Layer per payment provider. Each registers its notification channel (facade); SaoPay
    /// with an API URL also becomes THE payment gateway for refunds — otherwise the in-memory fake stays.
    /// </summary>
    private static void AddPaymentProviders(IServiceCollection services, PaymentProviderOptions payments)
    {
        if (payments.SaoPay is { } saoPay)
        {
            services.AddSingleton(saoPay);
            services.AddSingleton<IPaymentNotificationChannel, SaoPayNotifications>();
        }
        if (payments.ViXanh is { } viXanh)
        {
            services.AddSingleton(viXanh);
            services.AddSingleton<IPaymentNotificationChannel, ViXanhWebhooks>();
        }

        if (payments.SaoPay is { ApiBaseUrl: { } apiBaseUrl })
        {
            services.AddHttpClient<SaoPayClient>(http =>
            {
                http.BaseAddress = apiBaseUrl;
                http.Timeout = TimeSpan.FromSeconds(30);
            });
            services.AddTransient<IPaymentGateway, SaoPayPaymentGateway>();   // transient: a typed HttpClient must not be captured
        }
        else
        {
            services.AddSingleton<InMemoryPaymentGateway>();
            services.AddSingleton<IPaymentGateway>(sp => sp.GetRequiredService<InMemoryPaymentGateway>());
        }
    }

    /// <summary>Lab 27: the whole Ordering module, as the Bootstrapper composes it. Lab 30: and its payment providers.</summary>
    public static IServiceCollection AddOrderingModule(
        this IServiceCollection services, string? connectionString = null, PaymentProviderOptions? payments = null) =>
        services.AddOrderingApplication().AddOrderingInfrastructure(connectionString, payments);
}
