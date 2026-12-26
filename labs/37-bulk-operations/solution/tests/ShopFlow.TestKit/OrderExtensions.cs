using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Domain.Orders.Cancellation;

namespace ShopFlow.TestKit;

public static class OrderExtensions
{
    /// <summary>Lab 26: the most common cancellation in tests — the owner cancels her own order.</summary>
    public static Result CancelByCustomer(this Order order) => order.Cancel(new CustomerCancellation(order.CustomerId));
}
