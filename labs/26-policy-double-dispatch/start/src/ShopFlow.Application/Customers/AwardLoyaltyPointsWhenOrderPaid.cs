using ShopFlow.Application.Abstractions;
using ShopFlow.Application.Common;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;

namespace ShopFlow.Application.Customers;

/// <summary>
/// When an order is PAID (not merely placed — Marketing's rule), the customer earns loyalty points.
/// Another aggregate (Customer), another transaction: eventually consistent with the order.
/// (Module 4 moves Loyalty to its own service; this event then becomes an integration event — Lab 28.)
/// </summary>
public sealed class AwardLoyaltyPointsWhenOrderPaid(ICustomerRepository customers, IUnitOfWork unitOfWork) : IDomainEventHandler<OrderPaid>
{
    public async Task HandleAsync(OrderPaid domainEvent, CancellationToken ct = default)
    {
        var customer = await customers.GetAsync(domainEvent.CustomerId, ct);
        if (customer is null) return;

        customer.RecordPaidOrder(domainEvent.AmountPaid);
        await unitOfWork.SaveChangesAsync(ct);
    }
}
