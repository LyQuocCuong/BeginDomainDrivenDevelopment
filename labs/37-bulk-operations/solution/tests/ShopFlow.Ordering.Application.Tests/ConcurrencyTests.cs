using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Catalog;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Application.Behaviors;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Application.Tests.TestSupport;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Infrastructure;
using ShopFlow.Ordering.Infrastructure.Payments;

namespace ShopFlow.Ordering.Application.Tests;

public class ConcurrencyTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_conflict_becomes_an_expected_409_failure_for_a_Result()
    {
        var behavior = new ConcurrencyConflictBehavior<RefundOrderCommand, Result>();

        var result = await behavior.HandleAsync(new RefundOrderCommand(Guid.NewGuid(), 1m, "x"),
            () => throw new ConcurrencyConflictException("changed"), Ct);

        result.ShouldFailWith("concurrency.conflict");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public async Task A_conflict_in_a_request_that_cannot_return_a_Result_stays_an_exception()
    {
        var behavior = new ConcurrencyConflictBehavior<GetOrderByIdQuery, OrderDto?>();

        await Should.ThrowAsync<ConcurrencyConflictException>(() =>
            behavior.HandleAsync(new GetOrderByIdQuery(Guid.NewGuid()), () => throw new ConcurrencyConflictException("changed")));
    }

    [Fact]
    public async Task A_refund_goes_to_the_payment_provider_only_after_it_is_saved()
    {
        await using var services = new ServiceCollection().AddOrderingApplication().AddOrderingInfrastructure().AddCatalogModule().AddInventoryModule().BuildServiceProvider();
        var order = Order.StartCheckout(CustomerId.New(), new Email("an@example.com"));
        order.AddLine(new Sku("APP-PRO2"), new Quantity(1), Money.Vnd(4_500_000m)).ShouldSucceed();
        order.Place().ShouldSucceed();
        order.ConfirmPayment(order.AmountDue).ShouldSucceed();
        await services.GetRequiredService<IOrderRepository>().AddAsync(order, Ct);

        var result = await services.GetRequiredService<IDispatcher>()
            .SendAsync(new RefundOrderCommand(order.Id.Value, 1_000_000m, "scratched box"), Ct);

        result.ShouldSucceed();
        services.GetRequiredService<InMemoryPaymentGateway>().Refunds.ShouldHaveSingleItem().Amount.ShouldBe(Money.Vnd(1_000_000m));
    }
}
