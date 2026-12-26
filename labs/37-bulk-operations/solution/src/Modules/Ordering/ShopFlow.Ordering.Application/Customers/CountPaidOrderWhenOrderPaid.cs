using ShopFlow.Ordering.Application.Abstractions;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Application.Customers;

/// <summary>
/// When an order is PAID, the customer is no longer a first-time buyer (Lab 23). Another aggregate (Customer), another
/// transaction: eventually consistent with the order.
/// Lab 36: this handler used to award the loyalty points too. The points belong to the Loyalty context now, which hears
/// the same fact as OrderPaidIntegrationEvent — Ordering does not know Loyalty exists.
/// </summary>
public sealed class CountPaidOrderWhenOrderPaid(ICustomerRepository customers, IUnitOfWork unitOfWork) : IDomainEventHandler<OrderPaid>
{
    public async Task HandleAsync(OrderPaid domainEvent, CancellationToken ct = default)
    {
        var customer = await customers.GetAsync(domainEvent.CustomerId, ct);
        if (customer is null) return;

        customer.RecordPaidOrder();
        await unitOfWork.SaveChangesAsync(ct);
    }
}
