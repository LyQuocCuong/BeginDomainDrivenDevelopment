namespace ShopFlow.Ordering.Domain.Orders;

/// <summary>
/// Lab 21: ten statuses. Stored as TEXT (OrderConfiguration: HasConversion&lt;string&gt;), so the numeric order of the
/// members can change without a data migration. Which status can follow which lives in <see cref="OrderLifecycle"/>.
/// </summary>
public enum OrderStatus
{
    Draft,
    AwaitingPayment,
    Paid,
    Packed,            // Lab 21: the warehouse has packed the parcel
    Shipped,
    Delivered,         // Lab 21: the carrier confirmed delivery
    ReturnRequested,   // Lab 21: the customer asked to send it back
    Returned,          // Lab 21: the warehouse received the returned goods
    Refunded,          // Lab 18: everything paid was given back
    Cancelled,
}
