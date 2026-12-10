using FluentValidation;
using ShopFlow.Application.Abstractions;
using ShopFlow.Domain.Ordering;

namespace ShopFlow.Application.Ordering;

public sealed record OrderLineDto(string Sku, int Quantity, decimal UnitPrice);

/// <summary>What the outside world sees of an order: plain data, no behaviour, no domain types.</summary>
public sealed record OrderDto(Guid Id, Guid CustomerId, string CustomerEmail, string Status, decimal TotalAmount, decimal Discount,
    decimal ShippingFee, decimal AmountDue, string Currency,
    IReadOnlyList<OrderLineDto> Lines);

public sealed record GetOrderByIdQuery(Guid OrderId) : IQuery<OrderDto?>;

/// <summary>
/// QUERY: reads and maps, never changes state, never dispatches events.
/// It still loads the aggregate through the repository — fine for one order; Lab 17 shows why lists must not.
/// </summary>
public sealed class GetOrderByIdHandler(IOrderRepository orders) : IQueryHandler<GetOrderByIdQuery, OrderDto?>
{
    public async Task<OrderDto?> HandleAsync(GetOrderByIdQuery query, CancellationToken ct = default)
    {
        var order = await orders.GetAsync(new OrderId(query.OrderId), ct);
        return order is null ? null : ToDto(order);
    }

    internal static OrderDto ToDto(Order order) =>
        new(order.Id.Value, order.CustomerId.Value, order.CustomerEmail.Value, order.Status.ToString(), order.TotalAmount.Amount,
            order.Price?.Discount.Amount ?? 0m, order.Price?.ShippingFee.Amount ?? 0m, order.AmountDue.Amount,
            order.Currency.Code,
            order.Lines.Select(l => new OrderLineDto(l.Sku.Value, l.Quantity.Value, l.UnitPrice.Amount)).ToList());
}

public sealed class GetOrderByIdQueryValidator : AbstractValidator<GetOrderByIdQuery>
{
    public GetOrderByIdQueryValidator() => RuleFor(q => q.OrderId).NotEmpty();
}
