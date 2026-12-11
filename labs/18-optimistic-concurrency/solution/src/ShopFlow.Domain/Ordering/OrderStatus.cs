namespace ShopFlow.Domain.Ordering;

public enum OrderStatus
{
    Draft,
    AwaitingPayment,
    Paid,
    Shipped,
    Cancelled,
    Refunded,   // Lab 18: everything paid was given back
}
