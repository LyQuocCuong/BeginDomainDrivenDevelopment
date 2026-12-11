using ShopFlow.Application.Abstractions;
using ShopFlow.Application.Common;
using ShopFlow.Application.Notifications;
using ShopFlow.Domain.Carts;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;

namespace ShopFlow.Application.Ordering;

/// <summary>When an order is placed, the customer receives a confirmation e-mail.</summary>
public sealed class SendOrderConfirmationWhenOrderPlaced(ICustomerRepository customers, IEmailSender email)
    : IDomainEventHandler<OrderPlaced>
{
    public async Task HandleAsync(OrderPlaced domainEvent, CancellationToken ct = default)
    {
        var customer = await customers.GetAsync(domainEvent.CustomerId, ct);
        if (customer is null) return;

        await email.SendAsync(customer.Email.Value, $"ShopFlow: order {domainEvent.OrderId} received",
            $"Hi {customer.Name}, we received your order. Amount due: {domainEvent.AmountDue}.", ct);
    }
}

/// <summary>
/// When an order is placed, the customer's cart is emptied — in its OWN transaction (Lab 09: one aggregate per
/// transaction; Lab 11: Cart.Checkout deliberately does not clear the cart).
/// </summary>
public sealed class ClearCartWhenOrderPlaced(ICartRepository carts, IUnitOfWork unitOfWork) : IDomainEventHandler<OrderPlaced>
{
    public async Task HandleAsync(OrderPlaced domainEvent, CancellationToken ct = default)
    {
        var cart = await carts.GetForCustomerAsync(domainEvent.CustomerId, ct);
        if (cart is null || cart.IsEmpty) return;

        cart.Clear();
        await unitOfWork.SaveChangesAsync(ct);
    }
}
