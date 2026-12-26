using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.BuildingBlocks.Application;

namespace ShopFlow.Loyalty.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddLoyaltyApplication(this IServiceCollection services)
    {
        services.AddBuildingBlocks();
        services.AddHandlersFrom(typeof(DependencyInjection).Assembly);
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddScoped<LoyaltyIntegrationEvents>();
        return services;
    }

    /// <summary>The account as the read side shows it (shared by the EF Core and the in-memory read models).</summary>
    public static LoyaltyAccountDto ToDto(this Domain.LoyaltyAccount account) =>
        new(account.Id.Value, account.Tier.Name, account.Balance, account.Tier.Next?.Name, account.PointsToNextTier,
            account.Entries.OrderByDescending(e => e.At)
                .Select(e => new PointsEntryDto(e.Kind.ToString(), e.OrderId, e.Kind == Domain.EntryKind.Earned ? e.Points : -e.Points, e.At))
                .ToList());
}
