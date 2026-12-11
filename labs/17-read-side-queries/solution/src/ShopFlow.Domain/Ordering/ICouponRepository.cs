namespace ShopFlow.Domain.Ordering;

public interface ICouponRepository
{
    Task<Coupon?> FindAsync(string code, CancellationToken ct = default);
}
