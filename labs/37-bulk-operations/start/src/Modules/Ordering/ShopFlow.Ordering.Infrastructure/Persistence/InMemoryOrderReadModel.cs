using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Infrastructure.Persistence;

/// <summary>Read model over the in-memory store (unit tests). LINQ to objects — no SQL to optimise here.</summary>
public sealed class InMemoryOrderReadModel(InMemoryOrderRepository store) : IOrderReadModel
{
    public Task<OrderDto?> GetByIdAsync(Guid orderId, CancellationToken ct = default) =>
        Task.FromResult(store.All.FirstOrDefault(o => o.Id.Value == orderId) is { } order ? OrderDto.From(order) : null);

    public Task<PagedResult<OrderSummaryDto>> ListAsync(Guid? customerId, OrderStatus? status, int page, int pageSize,
        CancellationToken ct = default)
    {
        var matching = store.All
            .Where(o => o.ArchivedAt is null)   // Lab 37
            .Where(o => customerId is null || o.CustomerId.Value == customerId)
            .Where(o => status is null || o.Status == status)
            .OrderByDescending(o => o.Id.Value)
            .ToList();

        var items = matching.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(o => new OrderSummaryDto(o.Id.Value, o.CustomerId.Value, o.CustomerEmail.Value, o.Status.ToString(),
                o.AmountDue.Amount, o.Currency.Code))
            .ToList();

        return Task.FromResult(new PagedResult<OrderSummaryDto>(items, page, pageSize, matching.Count));
    }

    public Task<IReadOnlyList<Guid>> AwaitingPaymentPlacedBeforeAsync(DateTimeOffset placedBefore, int max,
        CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Guid>>(store.All
            .Where(o => o.Status == OrderStatus.AwaitingPayment && o.PlacedAt < placedBefore)
            .OrderBy(o => o.PlacedAt).Take(max).Select(o => o.Id.Value).ToList());
}
