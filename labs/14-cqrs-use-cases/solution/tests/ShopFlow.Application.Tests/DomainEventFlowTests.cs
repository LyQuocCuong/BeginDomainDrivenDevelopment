using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.Application.Abstractions;
using ShopFlow.Application.Common;
using ShopFlow.Application.Ordering;
using ShopFlow.Domain.Carts;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.SharedKernel;
using ShopFlow.Infrastructure;
using ShopFlow.Infrastructure.Notifications;
using ShopFlow.Infrastructure.Persistence;
using ShopFlow.Application.Tests.TestSupport;

namespace ShopFlow.Application.Tests;

/// <summary>The whole in-process flow, wired exactly like the API: AddApplication() + AddInfrastructure().</summary>
public class DomainEventFlowTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly ServiceProvider _services = new ServiceCollection()
        .AddApplication()
        .AddInfrastructure()
        .AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)))
        .BuildServiceProvider();

    private T Get<T>() where T : notnull => _services.GetRequiredService<T>();

    private async Task<Customer> CustomerWithCart(string sku)
    {
        var customer = Customer.Register("Tran Linh", new Email("linh@example.com"));
        await Get<ICustomerRepository>().AddAsync(customer);
        var cart = Cart.StartFor(customer.Id);
        cart.AddItem(new Sku(sku), new Quantity(1));
        await Get<ICartRepository>().AddAsync(cart);
        return customer;
    }

    [Fact]
    public async Task When_an_order_is_placed_the_customer_gets_an_email_and_her_cart_is_emptied()
    {
        var customer = await CustomerWithCart("APP-PRO2");

        await Get<IDispatcher>().SendAsync(new CheckoutCartCommand(customer.Id.Value), Ct);

        Get<InMemoryEmailSender>().Sent.ShouldHaveSingleItem().To.ShouldBe("linh@example.com");
        (await Get<ICartRepository>().GetForCustomerAsync(customer.Id, Ct))!.IsEmpty.ShouldBeTrue();
    }

    [Fact]
    public async Task Loyalty_points_are_earned_when_the_order_is_paid_not_when_it_is_placed()
    {
        var customer = await CustomerWithCart("APP-PRO2");
        var orderId = (await Get<IDispatcher>().SendAsync(new CheckoutCartCommand(customer.Id.Value), Ct)).ShouldSucceed();
        customer.LoyaltyPoints.ShouldBe(0);

        await Get<IDispatcher>().SendAsync(new ConfirmPaymentCommand(orderId, 5_000_000m), Ct);

        customer.LoyaltyPoints.ShouldBe(500);
    }

    [Fact]
    public async Task No_email_is_sent_when_saving_the_order_fails()
    {
        var customer = await CustomerWithCart("APP-PRO2");
        var email = new InMemoryEmailSender();
        var handler = new CheckoutCartHandler(Get<ICartRepository>(), Get<ICustomerRepository>(), Get<ICatalogPrices>(),
            Get<ICouponRepository>(), new FailingOrderRepository(), new PricingService(), new UnpaidOrdersPolicy(),
            Get<TimeProvider>(), new DomainEventDispatcher(new ServiceCollection()
                .AddSingleton<IDomainEventHandler<OrderPlaced>>(new SendOrderConfirmationWhenOrderPlaced(Get<ICustomerRepository>(), email))
                .BuildServiceProvider()));

        await Should.ThrowAsync<InvalidOperationException>(() => handler.HandleAsync(new CheckoutCartCommand(customer.Id.Value)));

        email.Sent.ShouldBeEmpty();
    }

    private sealed class FailingOrderRepository : IOrderRepository
    {
        public Task<Order?> GetAsync(OrderId id, CancellationToken ct = default) => Task.FromResult<Order?>(null);
        public Task<int> CountAwaitingPaymentAsync(CustomerId customerId, CancellationToken ct = default) => Task.FromResult(0);
        public Task AddAsync(Order order, CancellationToken ct = default) => Task.CompletedTask;
        public Task SaveChangesAsync(CancellationToken ct = default) => throw new InvalidOperationException("database is down");
    }
}
