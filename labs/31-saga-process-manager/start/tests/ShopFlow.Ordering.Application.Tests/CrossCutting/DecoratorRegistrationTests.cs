using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Catalog;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Application.Tests.TestSupport;
using ShopFlow.Ordering.Domain.Carts;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Infrastructure;
using ShopFlow.Ordering.Infrastructure.Payments;
using ShopFlow.Ordering.Infrastructure.Persistence;
using ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

namespace ShopFlow.Ordering.Application.Tests.CrossCutting;

/// <summary>Lab 25: how the decorators are COMPOSED by Scrutor — the order of Decorate calls is behaviour.</summary>
public class DecoratorRegistrationTests
{
    [Fact]
    public async Task Every_attempt_is_logged_because_logging_sits_inside_retry()
    {
        var sink = new LogSink();
        await using var services = new ServiceCollection().AddOrderingApplication().AddOrderingInfrastructure().AddCatalogModule().AddInventoryModule()
            .AddSingleton(sink)
            .AddSingleton(typeof(ILogger<>), typeof(ListLogger<>))
            .AddSingleton(PaymentRetryOptions.Immediate(retries: 2))   // the same two retries, without waiting
            .BuildServiceProvider();
        var order = PaidOrder();
        await services.GetRequiredService<IOrderRepository>().AddAsync(order, TestContext.Current.CancellationToken);
        var provider = services.GetRequiredService<InMemoryPaymentGateway>();
        provider.BeUnavailableFor(2);

        // The refund use case and its event handler are unchanged since Lab 16: they still just call IPaymentGateway.
        (await services.GetRequiredService<IDispatcher>().SendAsync(
            new RefundOrderCommand(order.Id.Value, 1_000_000m, "scratched box"), TestContext.Current.CancellationToken)).ShouldSucceed();

        provider.Refunds.ShouldHaveSingleItem();
        sink.Entries.Where(e => e.Message.StartsWith("Refund of")).Select(e => e.Level)
            .ShouldBe([LogLevel.Warning, LogLevel.Warning, LogLevel.Information]);   // Retrying(Logging(provider))
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Host=localhost;Database=never_opened")]   // resolving EF repositories opens no connection
    public void Repositories_of_aggregates_are_never_behind_a_cache(string? connectionString)
    {
        using var services = new ServiceCollection().AddOrderingApplication().AddOrderingInfrastructure(connectionString)
            .AddCatalogModule().AddInventoryModule(connectionString).BuildServiceProvider();
        using var scope = services.CreateScope();
        var inMemory = connectionString is null;

        // We load an aggregate to CHANGE it: it must be the current state, read by the unit of work that will save it.
        scope.ServiceProvider.GetRequiredService<IOrderRepository>().GetType()
            .ShouldBe(inMemory ? typeof(InMemoryOrderRepository) : typeof(EfOrderRepository));
        scope.ServiceProvider.GetRequiredService<ICustomerRepository>().GetType()
            .ShouldBe(inMemory ? typeof(InMemoryCustomerRepository) : typeof(EfCustomerRepository));
        scope.ServiceProvider.GetRequiredService<ICartRepository>().GetType()
            .ShouldBe(inMemory ? typeof(InMemoryCartRepository) : typeof(EfCartRepository));
    }

    private static Order PaidOrder()
    {
        var order = Order.StartCheckout(CustomerId.New(), new Email("an@example.com"));
        order.AddLine(new Sku("APP-PRO2"), new Quantity(1), Money.Vnd(4_500_000m)).ShouldSucceed();
        order.Place().ShouldSucceed();
        order.ConfirmPayment(order.AmountDue).ShouldSucceed();
        return order;
    }
}
