using ShopFlow.Domain.Ordering;

namespace ShopFlow.Application.Ordering;

public sealed record OrderLineDto(string Sku, int Quantity, decimal UnitPrice);

public sealed record OrderDto(Guid Id, Guid CustomerId, string CustomerEmail, string Status, decimal TotalAmount, decimal Discount,
    decimal ShippingFee, decimal AmountDue, string Currency,
    IReadOnlyList<OrderLineDto> Lines);

public sealed class GetOrderHandler(IOrderRepository orders)
{
    public async Task<OrderDto?> HandleAsync(Guid orderId, CancellationToken ct = default)
    {
        var order = await orders.GetAsync(new OrderId(orderId), ct);
        return order is null
            ? null
            : new OrderDto(order.Id.Value, order.CustomerId.Value, order.CustomerEmail.Value, order.Status.ToString(), order.TotalAmount.Amount,
                order.Price?.Discount.Amount ?? 0m, order.Price?.ShippingFee.Amount ?? 0m, order.AmountDue.Amount,
                order.Currency.Code,
                order.Lines.Select(l => new OrderLineDto(l.Sku.Value, l.Quantity.Value, l.UnitPrice.Amount)).ToList());
    }
}
