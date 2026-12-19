namespace ShopFlow.Ordering.Domain.Orders;

/// <summary>Lab 21: the business events that MOVE an order from one status to another (verbs of the Ubiquitous Language).</summary>
public enum OrderTrigger
{
    Place,
    ConfirmPayment,
    Pack,
    Ship,
    Deliver,
    RequestReturn,
    ReceiveReturn,
    RejectReturn,
    RefundPartially,   // part of the money back — the status does not change
    RefundInFull,      // everything paid is back → Refunded
    Cancel,
}
