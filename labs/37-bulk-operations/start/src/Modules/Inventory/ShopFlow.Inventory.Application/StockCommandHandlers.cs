using Microsoft.Extensions.Logging;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Inventory.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Inventory.Application;

// Lab 31 — Inventory no longer LISTENS to Ordering (Labs 27–30, choreography). It answers COMMANDS from Ordering's
// fulfilment process manager and REPLIES. Each handler:
//   1. starts at the inbox (CommandId): a redelivered command changes nothing — but it is still ANSWERED from the current
//      state, because the first reply may be the thing that was lost (crash after the commit, before the send);
//   2. ends expired holds first (the Reservation pattern's lazy expiry), then decides all lines or none;
//   3. returns the reply; Wolverine sends it after the handler succeeded.

/// <summary>Hold the order's units until <see cref="ReserveStock.HoldUntil"/> — all lines or none.</summary>
public sealed class ReserveStockHandler(
    IStockItemRepository stock, IInventoryInbox inbox, IInventoryUnitOfWork unitOfWork, TimeProvider clock,
    ILogger<ReserveStockHandler>? logger = null)
    : IIntegrationCommandHandler<ReserveStock, StockReply>
{
    public async Task<StockReply> HandleAsync(ReserveStock command, CancellationToken ct = default)
    {
        var items = await StockLines.LoadAsync(stock, command.Items, ct);

        if (!await inbox.TryStartAsync(command.CommandId, nameof(ReserveStockHandler), ct))
            return command.Items.All(l => items.TryGetValue(new Sku(l.Sku), out var i) && i.HasReservationFor(command.OrderId))
                ? new ReservationMade(command.OrderId, command.Items, command.HoldUntil)
                : new ReservationRefused(command.OrderId, "The stock is no longer held for this order.");

        StockLines.ReleaseExpired(items.Values, clock.GetUtcNow());

        if (StockLines.FirstProblem(items, command.OrderId, command.Items) is { } problem)
        {
            logger?.LogWarning("Order {OrderId} could not be reserved: {Problem}", command.OrderId, problem);
            await unitOfWork.SaveChangesAsync(ct);   // records the command (and the expired holds): retrying cannot help
            return new ReservationRefused(command.OrderId, problem);
        }

        foreach (var line in command.Items)
            items[new Sku(line.Sku)].Reserve(command.OrderId, new Quantity(line.Quantity), command.HoldUntil);
        await unitOfWork.SaveChangesAsync(ct);
        return new ReservationMade(command.OrderId, command.Items, command.HoldUntil);
    }
}

/// <summary>The order was paid: its holds no longer expire. A hold that expired is taken again if the units are still there.</summary>
public sealed class ConfirmReservationHandler(
    IStockItemRepository stock, IInventoryInbox inbox, IInventoryUnitOfWork unitOfWork, TimeProvider clock)
    : IIntegrationCommandHandler<ConfirmReservation, StockReply>
{
    public async Task<StockReply> HandleAsync(ConfirmReservation command, CancellationToken ct = default)
    {
        var items = await StockLines.LoadAsync(stock, command.Items, ct);

        if (!await inbox.TryStartAsync(command.CommandId, nameof(ConfirmReservationHandler), ct))
            return command.Items.All(l => items.TryGetValue(new Sku(l.Sku), out var i)
                                          && i.Reservations.Any(r => r.OrderId == command.OrderId && r.HoldUntil is null))
                ? new ReservationConfirmed(command.OrderId)
                : new ReservationLost(command.OrderId, "The stock is no longer held for this order.");

        StockLines.ReleaseExpired(items.Values, clock.GetUtcNow());

        if (StockLines.FirstProblem(items, command.OrderId, command.Items) is { } problem)
        {
            await unitOfWork.SaveChangesAsync(ct);
            return new ReservationLost(command.OrderId, problem);
        }

        foreach (var line in command.Items)
            items[new Sku(line.Sku)].Confirm(command.OrderId, new Quantity(line.Quantity));
        await unitOfWork.SaveChangesAsync(ct);
        return new ReservationConfirmed(command.OrderId);
    }
}

/// <summary>A compensation: give back everything the order holds. Nothing to answer — and safe to do twice.</summary>
public sealed class ReleaseStockHandler(IStockItemRepository stock, IInventoryInbox inbox, IInventoryUnitOfWork unitOfWork)
    : IIntegrationCommandHandler<ReleaseStock>
{
    public async Task HandleAsync(ReleaseStock command, CancellationToken ct = default)
    {
        if (!await inbox.TryStartAsync(command.CommandId, nameof(ReleaseStockHandler), ct))
            return;

        foreach (var item in (await StockLines.LoadAsync(stock, command.Items, ct)).Values)
            item.Release(command.OrderId, command.Reason);
        await unitOfWork.SaveChangesAsync(ct);
    }
}

internal static class StockLines
{
    public static async Task<Dictionary<Sku, StockItem>> LoadAsync(
        IStockItemRepository stock, IReadOnlyList<StockLine> lines, CancellationToken ct) =>
        (await stock.FindManyAsync(lines.Select(l => new Sku(l.Sku)).ToList(), ct)).ToDictionary(i => i.Sku);

    public static void ReleaseExpired(IEnumerable<StockItem> items, DateTimeOffset now)
    {
        foreach (var item in items) item.ReleaseExpired(now);
    }

    /// <summary>Checks EVERY line before anything is held: one missing unit means nothing is held.</summary>
    public static string? FirstProblem(Dictionary<Sku, StockItem> items, Guid orderId, IReadOnlyList<StockLine> lines)
    {
        foreach (var line in lines)
        {
            var possible = items.TryGetValue(new Sku(line.Sku), out var item)
                ? item.CanReserve(orderId, new Quantity(line.Quantity))
                : InventoryErrors.UnknownSku(line.Sku);
            if (possible.IsFailure) return possible.Error.Message;
        }
        return null;
    }
}
