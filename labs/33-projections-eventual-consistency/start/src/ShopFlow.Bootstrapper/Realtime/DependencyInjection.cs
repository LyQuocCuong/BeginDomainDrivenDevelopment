using ShopFlow.BuildingBlocks.Application;

namespace ShopFlow.Bootstrapper.Realtime;

public static class DependencyInjection
{
    /// <summary>
    /// Lab 33: live order grids. Presentation, not business: it subscribes to Ordering's domain events, and nothing in
    /// Ordering knows that SignalR exists.
    /// </summary>
    public static IServiceCollection AddOrderListUpdates(this IServiceCollection services)
    {
        services.AddSignalR();
        services.AddSingleton<OrderChangeFeed>();
        services.AddHostedService<OrderChangeBroadcaster>();
        return services.AddHandlersFrom(typeof(DependencyInjection).Assembly);
    }

    public static void MapOrderListUpdates(this IEndpointRouteBuilder app) => app.MapHub<OrdersHub>("/hubs/orders");
}
