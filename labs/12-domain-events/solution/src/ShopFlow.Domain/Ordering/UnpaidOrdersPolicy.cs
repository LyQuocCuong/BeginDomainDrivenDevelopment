using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.Ordering;

/// <summary>
/// DOMAIN SERVICE for the rule Lab 09 took out of the Customer aggregate: a customer may have at most 3 orders awaiting
/// payment. The DECISION lives in the domain; the DATA (how many unpaid orders) is fetched by the application service
/// and passed in — the domain stays pure (Khorikov's trilemma: purity over completeness of the data access).
/// Two simultaneous checkouts can still slip through → corrective policy: unpaid orders are cancelled after 24h.
/// </summary>
public sealed class UnpaidOrdersPolicy
{
    public const int MaxUnpaidOrders = 3;

    public void EnsureCustomerMayPlaceAnother(int ordersAwaitingPayment)
    {
        if (ordersAwaitingPayment >= MaxUnpaidOrders)
            throw new DomainException(
                $"You already have {ordersAwaitingPayment} orders awaiting payment. Please pay or cancel one first.");
    }
}
