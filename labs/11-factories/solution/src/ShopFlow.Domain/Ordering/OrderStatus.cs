namespace ShopFlow.Domain.Ordering;

public enum OrderStatus
{
    Draft,
    AwaitingPayment,
    Paid,
    Shipped,
    Cancelled,
}
