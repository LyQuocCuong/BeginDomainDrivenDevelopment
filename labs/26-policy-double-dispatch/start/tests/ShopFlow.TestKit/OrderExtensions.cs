using ShopFlow.Domain.Common;
using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.Ordering.Cancellation;

namespace ShopFlow.TestKit;

public static class OrderExtensions
{
    /// <summary>Lab 26: the most common cancellation in tests — the owner cancels her own order.</summary>
    public static Result CancelByCustomer(this Order order) => order.Cancel(new CustomerCancellation(order.CustomerId));
}
