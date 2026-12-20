using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Loyalty.Contracts;
using ShopFlow.Ordering.Application.Abstractions;
using ShopFlow.Ordering.Domain.Customers;

namespace ShopFlow.Ordering.Application.Customers;

/// <summary>
/// Lab 36 — Loyalty (upstream for tiers) decided a member reached a new tier; Ordering updates ITS COPY, which pricing
/// reads at checkout. Ordering does not re-check the thresholds: the decision is Loyalty's, Ordering only conforms.
/// Delivered at least once and possibly late: applying the same tier twice is harmless (idempotent by nature).
/// </summary>
public sealed class MoveCustomerToTierWhenMembershipChanged(ICustomerRepository customers, IUnitOfWork unitOfWork)
    : IIntegrationEventHandler<MembershipTierChangedIntegrationEvent>
{
    public async Task HandleAsync(MembershipTierChangedIntegrationEvent integrationEvent, CancellationToken ct = default)
    {
        var customer = await customers.GetAsync(new CustomerId(integrationEvent.CustomerId), ct);
        if (customer is null) return;   // a member Ordering never sold to: nothing to price

        // Unknown tier name = Loyalty added a tier Ordering has no price rule for yet: fail loudly (dead letter), not silently.
        var tier = MembershipTier.FromName(integrationEvent.Tier);
        if (customer.Tier == tier) return;

        customer.MoveToTier(tier);
        await unitOfWork.SaveChangesAsync(ct);
    }
}
