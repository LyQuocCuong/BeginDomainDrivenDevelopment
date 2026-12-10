using ShopFlow.Domain.Ordering;

namespace ShopFlow.Application.Ordering;

public sealed record PlaceOrderLine(string Sku, int Quantity, decimal UnitPrice);

public sealed record PlaceOrderCommand(string CustomerEmail, IReadOnlyList<PlaceOrderLine> Lines);

/// <summary>
/// Application service (use case): orchestrates, holds NO business rule. The rules are in Order.
/// Lab 14 turns this into a command handler behind a small dispatcher.
/// </summary>
public sealed class PlaceOrderHandler(IOrderRepository orders)
{
    public async Task<Guid> HandleAsync(PlaceOrderCommand command, CancellationToken ct = default)
    {
        var order = Order.StartCheckout(command.CustomerEmail);
        foreach (var line in command.Lines)
            order.AddLine(line.Sku, line.Quantity, line.UnitPrice);
        order.Place();

        await orders.AddAsync(order, ct);
        await orders.SaveChangesAsync(ct);
        return order.Id;
    }
}
