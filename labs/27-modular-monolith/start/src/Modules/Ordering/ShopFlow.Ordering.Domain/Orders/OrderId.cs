namespace ShopFlow.Ordering.Domain.Orders;

/// <summary>
/// Strongly-typed identity of an Order. A CustomerId can no longer be passed where an OrderId is expected —
/// the compiler refuses. Guid v7 is time-ordered, so new ids are generated in the domain and still index well.
/// </summary>
public readonly record struct OrderId(Guid Value)
{
    public static OrderId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
