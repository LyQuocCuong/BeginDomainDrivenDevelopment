using ShopFlow.Ordering.Domain.Orders.Promotions;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Catalog;
using ShopFlow.Ordering.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Domain.Carts;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Infrastructure;
using ShopFlow.Ordering.Infrastructure.Notifications;
using ShopFlow.Ordering.Infrastructure.Persistence;
using ShopFlow.Ordering.Application.Tests.TestSupport;

namespace ShopFlow.Ordering.Application.Tests;

/// <summary>The whole in-process flow, wired exactly like the API: AddOrderingApplication() + AddOrderingInfrastructure().</summary>
public class DomainEventFlowTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly ServiceProvider _services = new ServiceCollection()
        .AddOrderingApplication()
        .AddOrderingInfrastructure().AddCatalogModule().AddInventoryModule()
        .AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)))
        .BuildServiceProvider();

    private T Get<T>() where T : notnull => _services.GetRequiredService<T>();

    private async Task<Customer> CustomerWithCart(string sku)
    {
        var customer = CustomerMother.Linh();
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
    public async Task A_paid_order_is_counted_when_it_is_paid_not_when_it_is_placed()
    {
        // Lab 36: the POINTS are the Loyalty context's (ShopFlow.Loyalty.Tests); Ordering only counts paid orders.
        var customer = await CustomerWithCart("APP-PRO2");
        var orderId = (await Get<IDispatcher>().SendAsync(new CheckoutCartCommand(customer.Id.Value), Ct)).ShouldSucceed();
        customer.PaidOrders.ShouldBe(0);

        await Get<IDispatcher>().SendAsync(new ConfirmPaymentCommand(orderId, 4_500_000m), Ct);   // WELCOME-VIP 10% (Lab 23)

        customer.PaidOrders.ShouldBe(1);   // she is no longer a first-time buyer
    }

    [Fact]
    public async Task No_email_is_sent_when_saving_the_order_fails()
    {
        var customer = await CustomerWithCart("APP-PRO2");
        var handler = new CheckoutCartHandler(Get<ICartRepository>(), Get<ICustomerRepository>(), Get<ICatalogPrices>(), Get<IInventoryModule>(),
            Get<ICouponRepository>(), Get<IPromotionRepository>(), Get<IOrderRepository>(), new PricingService(), Carriers.AsRegistered(), new UnpaidOrdersPolicy(),
            Get<TimeProvider>(), new FailingUnitOfWork());

        await Should.ThrowAsync<InvalidOperationException>(() => handler.HandleAsync(new CheckoutCartCommand(customer.Id.Value)));

        Get<InMemoryEmailSender>().Sent.ShouldBeEmpty();
    }

    /// <summary>The commit fails → the unit of work never reaches the dispatch step.</summary>
    private sealed class FailingUnitOfWork : IUnitOfWork
    {
        public Task SaveChangesAsync(CancellationToken ct = default) => throw new InvalidOperationException("database is down");
    }
}
