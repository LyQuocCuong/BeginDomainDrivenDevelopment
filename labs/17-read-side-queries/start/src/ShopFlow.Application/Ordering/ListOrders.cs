using FluentValidation;
using ShopFlow.Application.Abstractions;
using ShopFlow.Application.Common;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Ordering;

namespace ShopFlow.Application.Ordering;

/// <summary>Back-office list: filter by customer and/or status, one page at a time.</summary>
public sealed record ListOrdersQuery(Guid? CustomerId = null, string? Status = null, int Page = 1, int PageSize = 20)
    : IQuery<Result<PagedResult<OrderSummaryDto>>>
{
    public const int MaxPageSize = 100;
}

public sealed class ListOrdersHandler(IOrderReadModel orders)
    : IQueryHandler<ListOrdersQuery, Result<PagedResult<OrderSummaryDto>>>
{
    public async Task<Result<PagedResult<OrderSummaryDto>>> HandleAsync(ListOrdersQuery query, CancellationToken ct = default)
    {
        OrderStatus? status = query.Status is null ? null : Enum.Parse<OrderStatus>(query.Status, ignoreCase: true);
        return await orders.ListAsync(query.CustomerId, status, query.Page, query.PageSize, ct);
    }
}

/// <summary>
/// A list endpoint without a page-size limit is an outage waiting for a big customer: pageSize=100000 is refused
/// before it reaches the database.
/// </summary>
public sealed class ListOrdersQueryValidator : AbstractValidator<ListOrdersQuery>
{
    public ListOrdersQueryValidator()
    {
        // TODO Lab 17: Page ≥ 1; PageSize between 1 and ListOrdersQuery.MaxPageSize;
        //   Status null or the name of an OrderStatus (Enum.TryParse, ignoring case).
    }
}
