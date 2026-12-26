using Microsoft.Extensions.Logging;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Loyalty.Domain;
using ShopFlow.Ordering.Contracts;
using ShopFlow.SharedKernel;

namespace ShopFlow.Loyalty.Application;

/// <summary>
/// Lab 36 — Ordering said an order was PAID: the member earns its points. The handler only translates Ordering's
/// published language into Loyalty's model and loads/saves; the rules (once per order, multiplier, tier) are the
/// aggregate's. Delivered at least once: <see cref="LoyaltyAccount.Earn"/> is idempotent per order — no inbox table needed.
/// </summary>
public sealed class EarnPointsWhenOrderPaid(
    ILoyaltyAccountRepository accounts, ILoyaltyUnitOfWork unitOfWork, ILogger<EarnPointsWhenOrderPaid> logger)
    : IIntegrationEventHandler<OrderPaidIntegrationEvent>
{
    public async Task HandleAsync(OrderPaidIntegrationEvent paid, CancellationToken ct = default)
    {
        // A message written before Lab 36 has no customer and no amount (the fields were added with defaults).
        if (paid.CustomerId == Guid.Empty)
        {
            logger.LogWarning("Order {OrderId} was paid before Loyalty listened: no customer in the event, no points.", paid.OrderId);
            return;
        }

        var account = await accounts.OpenedFor(new MemberId(paid.CustomerId), ct);
        account.Earn(paid.OrderId, new Money(paid.AmountPaid, Currency.FromCode(paid.Currency)), paid.OccurredAt);
        await unitOfWork.SaveChangesAsync(ct);
    }
}

/// <summary>Lab 36 — Ordering refunded (part of) an order: the points that money earned go back.</summary>
public sealed class ReversePointsWhenOrderRefunded(ILoyaltyAccountRepository accounts, ILoyaltyUnitOfWork unitOfWork)
    : IIntegrationEventHandler<OrderRefundedIntegrationEvent>
{
    public async Task HandleAsync(OrderRefundedIntegrationEvent refunded, CancellationToken ct = default)
    {
        var account = await accounts.GetAsync(new MemberId(refunded.CustomerId), ct);
        if (account is null) return;   // never earned anything here

        account.Reverse(refunded.OrderId, refunded.EventId, new Money(refunded.Amount, Currency.FromCode(refunded.Currency)),
            refunded.OccurredAt);
        await unitOfWork.SaveChangesAsync(ct);
    }
}

internal static class AccountLookup
{
    /// <summary>The member's account — opened on her first paid order (every customer is a member, Regular at first).</summary>
    public static async Task<LoyaltyAccount> OpenedFor(this ILoyaltyAccountRepository accounts, MemberId member, CancellationToken ct)
    {
        if (await accounts.GetAsync(member, ct) is { } existing) return existing;

        var opened = LoyaltyAccount.Open(member);
        await accounts.AddAsync(opened, ct);
        return opened;
    }
}
