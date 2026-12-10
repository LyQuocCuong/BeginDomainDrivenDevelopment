using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Application.Ordering;

// Commands stay primitive: they are the shape of the outside world (JSON). The handler turns them into
// value objects at the boundary — invalid input fails right here, before any domain logic runs.
public sealed record PlaceOrderLine(string Sku, int Quantity, decimal UnitPrice);

public sealed record PlaceOrderCommand(Guid CustomerId, string CustomerEmail, IReadOnlyList<PlaceOrderLine> Lines);

/// <summary>
/// Application service (use case): orchestrates, holds NO business rule. The rules are in Order and the value objects.
/// Lab 14 turns this into a command handler behind a small dispatcher.
/// </summary>
public sealed class PlaceOrderHandler(IOrderRepository orders)
{
    public async Task<Guid> HandleAsync(PlaceOrderCommand command, CancellationToken ct = default)
    {
        var order = Order.StartCheckout(new CustomerId(command.CustomerId), new Email(command.CustomerEmail));
        foreach (var line in command.Lines)
            order.AddLine(new Sku(line.Sku), new Quantity(line.Quantity), Money.Vnd(line.UnitPrice));
        order.Place();

        await orders.AddAsync(order, ct);
        await orders.SaveChangesAsync(ct);
        return order.Id.Value; // ids leave the domain as primitives
    }
}
