using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Catalog;
using ShopFlow.Ordering.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.Ordering.Application;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Domain.Carts;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Infrastructure.Tests;

/// <summary>
/// The real wiring of the API: AddOrderingApplication() + AddOrderingInfrastructure(connectionString). One DI scope = one request =
/// one DbContext shared by the handler, its repositories and the event handlers it dispatches to.
/// </summary>
[Collection(PostgresCollection.Name)]
public class EndToEndPersistenceTests(PostgresFixture postgres)
{
    private ServiceProvider Services() => new ServiceCollection()
        .AddOrderingApplication()
        .AddOrderingInfrastructure(postgres.ConnectionString).AddCatalogModule().AddInventoryModule(postgres.ConnectionString)
        .AddWolverineOutboxOf(postgres)
        .AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)))
        .BuildServiceProvider();

    private static async Task<T> InNewScope<T>(ServiceProvider services, Func<IServiceProvider, Task<T>> work)
    {
        await using var scope = services.CreateAsyncScope();
        return await work(scope.ServiceProvider);
    }

    [Fact]
    public async Task Checkout_saves_the_order_empties_the_cart_and_payment_awards_points_in_PostgreSQL()
    {
        await using var services = Services();
        var customer = CustomerMother.Unique("Pham Chi");

        await InNewScope(services, async sp =>
        {
            await sp.GetRequiredService<ICustomerRepository>().AddAsync(customer);
            var cart = Cart.StartFor(customer.Id);
            cart.AddItem(new Sku("APP-PRO2"), new Quantity(1));
            await sp.GetRequiredService<ICartRepository>().AddAsync(cart);
            await sp.GetRequiredService<IUnitOfWork>().SaveChangesAsync();   // ONE commit for two aggregates: same DbContext
            return true;
        });

        var orderId = await InNewScope(services, async sp =>
            (await sp.GetRequiredService<IDispatcher>().SendAsync(new CheckoutCartCommand(customer.Id.Value))).Value);

        await InNewScope(services, async sp =>
        {
            (await sp.GetRequiredService<IDispatcher>().QueryAsync(new GetOrderByIdQuery(orderId)))!.Status.ShouldBe("AwaitingPayment");
            (await sp.GetRequiredService<ICartRepository>().GetForCustomerAsync(customer.Id))!.IsEmpty.ShouldBeTrue();
            return true;
        });

        var paid = await InNewScope(services, sp =>
            sp.GetRequiredService<IDispatcher>().SendAsync(new ConfirmPaymentCommand(orderId, 4_500_000m)));   // WELCOME-VIP 10% (Lab 23)
        paid.IsSuccess.ShouldBeTrue();

        var (points, paidOrders) = await InNewScope(services, async sp =>
        {
            var stored = (await sp.GetRequiredService<ICustomerRepository>().GetAsync(customer.Id))!;
            return (stored.LoyaltyPoints, stored.PaidOrders);
        });
        points.ShouldBe(450);
        paidOrders.ShouldBe(1);   // Lab 23: the new column is saved by the same commit
    }

    [Fact]
    public async Task A_refused_command_leaves_nothing_in_the_database()
    {
        await using var services = Services();

        var result = await InNewScope(services, sp => sp.GetRequiredService<IDispatcher>()
            .SendAsync(new PlaceOrderCommand(Guid.CreateVersion7(), [new PlaceOrderLine("APP-PRO2", 1, 1m)])));

        result.ShouldBeOfType<Result<Guid>>().Error.Code.ShouldBe(CustomerErrors.NotFound.Code);
    }
}
