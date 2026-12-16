using FluentValidation;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Application.Orders;

public sealed record OrderLineDto(string Sku, int Quantity, decimal UnitPrice);

/// <summary>What the outside world sees of an order: plain data, no behaviour, no domain types.</summary>
public sealed record OrderDto(Guid Id, Guid CustomerId, string CustomerEmail, string Status, decimal TotalAmount, decimal Discount,
    decimal ShippingFee, decimal AmountDue, string Currency,
    IReadOnlyList<OrderLineDto> Lines)
{
    /// <summary>The detail screen shows everything, so mapping a whole (untracked) order is fine here.</summary>
    public static OrderDto From(Order order) =>
        new(order.Id.Value, order.CustomerId.Value, order.CustomerEmail.Value, order.Status.ToString(), order.TotalAmount.Amount,
            order.Price?.Discount.Amount ?? 0m, order.Price?.ShippingFee.Amount ?? 0m, order.AmountDue.Amount,
            order.Currency.Code,
            order.Lines.Select(l => new OrderLineDto(l.Sku.Value, l.Quantity.Value, l.UnitPrice.Amount)).ToList());
}

public sealed record GetOrderByIdQuery(Guid OrderId) : IQuery<OrderDto?>;

/// <summary>QUERY: reads through the read model (Lab 17), never through IOrderRepository; never changes state.</summary>
public sealed class GetOrderByIdHandler(IOrderReadModel orders) : IQueryHandler<GetOrderByIdQuery, OrderDto?>
{
    public Task<OrderDto?> HandleAsync(GetOrderByIdQuery query, CancellationToken ct = default) =>
        orders.GetByIdAsync(query.OrderId, ct);
}

public sealed class GetOrderByIdQueryValidator : AbstractValidator<GetOrderByIdQuery>
{
    public GetOrderByIdQueryValidator() => RuleFor(q => q.OrderId).NotEmpty();
}
