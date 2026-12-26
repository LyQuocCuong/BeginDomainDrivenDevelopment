using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ShopFlow.Loyalty.Application;
using ShopFlow.Loyalty.Domain;

namespace ShopFlow.Loyalty.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Lab 36: the Loyalty module. A connection string → EF Core in schema "loyalty"; none → in memory (fast tests).</summary>
    public static IServiceCollection AddLoyaltyModule(this IServiceCollection services, string? connectionString = null)
    {
        services.AddLoyaltyApplication();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<LoyaltyEventLog>();

        if (connectionString is null)
        {
            services.AddSingleton(InMemoryLoyaltyAccounts.WithDemoMembers());
            services.AddSingleton<ILoyaltyAccountRepository>(sp => sp.GetRequiredService<InMemoryLoyaltyAccounts>());
            services.AddSingleton<ILoyaltyReadModel>(sp => sp.GetRequiredService<InMemoryLoyaltyAccounts>());
            services.AddScoped<ILoyaltyUnitOfWork, InMemoryLoyaltyUnitOfWork>();
        }
        else
        {
            services.AddDbContext<LoyaltyDbContext>(options => LoyaltyDbContext.Configure(options, connectionString));
            services.AddScoped<ILoyaltyAccountRepository, EfLoyaltyAccountRepository>();
            services.AddScoped<ILoyaltyReadModel, EfLoyaltyReadModel>();
            services.AddScoped<ILoyaltyUnitOfWork, EfLoyaltyUnitOfWork>();
        }
        return services;
    }

    /// <summary>Development and tests: Loyalty's schema at the latest migration (nothing to do in memory).</summary>
    public static async Task PrepareLoyaltyStoreAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        if (services.GetService<LoyaltyDbContext>() is { } db)
            await db.Database.MigrateAsync(ct);
    }
}
