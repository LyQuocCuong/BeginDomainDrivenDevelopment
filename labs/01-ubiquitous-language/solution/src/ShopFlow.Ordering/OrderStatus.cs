namespace ShopFlow.Ordering;

/// <summary>
/// Lifecycle of an order, in the words of ShopFlow's domain experts (see docs/glossary-ordering.md).
/// "Confirmed" is deliberately NOT a status: it meant "placed" to Sales and "paid" to the Warehouse.
/// </summary>
public enum OrderStatus
{
    /// <summary>The customer is still choosing items at checkout. Nothing is promised yet.</summary>
    Draft,

    /// <summary>The customer placed the order; prices are locked; we wait for the money.</summary>
    AwaitingPayment,

    /// <summary>The full amount was received. The warehouse may start picking.</summary>
    Paid,

    /// <summary>Cancelled before payment. Kept for history, never deleted.</summary>
    Cancelled,
}
