using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Application.Orders;

/// <summary>A row of the back-office order list: only what the screen shows — no lines, no behaviour.</summary>
public sealed record OrderSummaryDto(Guid Id, Guid CustomerId, string CustomerEmail, string Status, decimal AmountDue, string Currency);

/// <summary>
/// Lab 17 — the READ side's port. Queries do not go through repositories or aggregates: a repository exists to load
/// a whole aggregate so it can protect its invariants while CHANGING. A screen that only READS needs a projection
/// shaped like the screen, from storage that may even be a different model (a view, a read table — Module 5).
/// It lives in Application (not Domain): it speaks in DTOs, not in domain concepts.
/// </summary>
public interface IOrderReadModel
{
    Task<OrderDto?> GetByIdAsync(Guid orderId, CancellationToken ct = default);

    /// <summary>Newest first (ids are Guid v7, time-ordered). <paramref name="page"/> starts at 1.</summary>
    Task<PagedResult<OrderSummaryDto>> ListAsync(Guid? customerId, OrderStatus? status, int page, int pageSize,
        CancellationToken ct = default);

    /// <summary>Lab 26: ids of orders still awaiting payment that were placed before <paramref name="placedBefore"/>, oldest first.</summary>
    Task<IReadOnlyList<Guid>> AwaitingPaymentPlacedBeforeAsync(DateTimeOffset placedBefore, int max, CancellationToken ct = default);
}
