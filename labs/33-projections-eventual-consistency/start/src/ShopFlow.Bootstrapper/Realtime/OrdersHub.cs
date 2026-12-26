using Microsoft.AspNetCore.SignalR;

namespace ShopFlow.Bootstrapper.Realtime;

/// <summary>
/// Lab 33: "orders changed — your grid may be out of date". A HINT, not data: it carries ids only, so it leaks nothing and
/// losing one breaks nothing. The grid reads the orders itself, through GET /api/v1/orders.
/// </summary>
/// <param name="Count">How many different orders changed.</param>
/// <param name="OrderIds">Which ones — or null when there are too many to list: just reload.</param>
public sealed record OrderListChange(int Count, IReadOnlyList<Guid>? OrderIds);

/// <summary>What the server may call in the browser (a strongly typed hub: no method names in strings).</summary>
public interface IOrderListClient
{
    Task OrdersChanged(OrderListChange change);
}

/// <summary>
/// The back-office order grids connect here (/hubs/orders). Clients only listen, so the hub has no methods. ShopFlow's labs
/// have no login; a real back office adds [Authorize], and one group per tenant or shop.
/// </summary>
public sealed class OrdersHub : Hub<IOrderListClient>;
