namespace ShopFlow.Ordering.Domain.Orders;

public interface ICouponRepository
{
    Task<Coupon?> FindAsync(string code, CancellationToken ct = default);
}
