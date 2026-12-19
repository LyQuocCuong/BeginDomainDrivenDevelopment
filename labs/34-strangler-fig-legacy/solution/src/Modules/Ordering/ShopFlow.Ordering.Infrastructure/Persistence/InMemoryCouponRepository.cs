using System.Collections.Concurrent;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Infrastructure.Persistence;

public sealed class InMemoryCouponRepository : ICouponRepository
{
    private readonly ConcurrentDictionary<string, Coupon> _coupons = new(StringComparer.OrdinalIgnoreCase);

    public static InMemoryCouponRepository WithDemoCoupons()
    {
        var repository = new InMemoryCouponRepository();
        repository.Add(new Coupon("WELCOME10", 10m, Money.Vnd(200_000m), new DateOnly(2027, 12, 31)));
        repository.Add(new Coupon("BLACKFRIDAY", 20m, Money.Vnd(1_000_000m), new DateOnly(2026, 11, 30)));
        // Lab 24: an amount-off coupon — stacks with one percentage coupon.
        repository.Add(Coupon.AmountOffCoupon("GIAM100K", Money.Vnd(100_000m), Money.Vnd(800_000m), new DateOnly(2027, 12, 31)));
        return repository;
    }

    public void Add(Coupon coupon) => _coupons[coupon.Code] = coupon;

    public Task<Coupon?> FindAsync(string code, CancellationToken ct = default) =>
        Task.FromResult(_coupons.GetValueOrDefault(code.Trim()));
}
