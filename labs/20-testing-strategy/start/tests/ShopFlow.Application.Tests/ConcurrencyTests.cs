using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Application.Abstractions;
using ShopFlow.Application.Behaviors;
using ShopFlow.Application.Ordering;
using ShopFlow.Application.Tests.TestSupport;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.SharedKernel;
using ShopFlow.Infrastructure;
using ShopFlow.Infrastructure.Payments;

namespace ShopFlow.Application.Tests;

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
        await using var services = new ServiceCollection().AddApplication().AddInfrastructure().BuildServiceProvider();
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
