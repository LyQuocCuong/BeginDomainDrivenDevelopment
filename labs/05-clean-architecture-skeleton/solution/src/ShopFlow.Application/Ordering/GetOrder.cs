using ShopFlow.Domain.Ordering;

namespace ShopFlow.Application.Ordering;

public sealed record OrderLineDto(string Sku, int Quantity, decimal UnitPrice);

public sealed record OrderDto(Guid Id, string CustomerEmail, string Status, decimal TotalAmount, IReadOnlyList<OrderLineDto> Lines);

public sealed class GetOrderHandler(IOrderRepository orders)
{
    public async Task<OrderDto?> HandleAsync(Guid orderId, CancellationToken ct = default)
    {
        var order = await orders.GetAsync(orderId, ct);
        return order is null
            ? null
            : new OrderDto(order.Id, order.CustomerEmail, order.Status.ToString(), order.TotalAmount,
                order.Lines.Select(l => new OrderLineDto(l.Sku, l.Quantity, l.UnitPrice)).ToList());
    }
}
