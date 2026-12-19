namespace ShopFlow.BuildingBlocks.Application;

/// <summary>One page of a list, plus what a client needs to draw the pager.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => TotalCount == 0 ? 0 : (TotalCount + PageSize - 1) / PageSize;
}
