using ShopFlow.Application.Ordering;
using ShopFlow.Domain.Common;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Application.Tests.Ordering;

public class PlaceOrderHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly InMemoryOrderRepository _orders = new();

    [Fact]
    public async Task Placing_an_order_stores_it_awaiting_payment()
    {
        var id = await new PlaceOrderHandler(_orders).HandleAsync(
            new PlaceOrderCommand(Guid.CreateVersion7(), "an@example.com", [new PlaceOrderLine("APP-PRO2", 1, 5_000_000m)]), Ct);

        var order = await new GetOrderHandler(_orders).HandleAsync(id, Ct);
        order.ShouldNotBeNull();
        order.Status.ShouldBe("AwaitingPayment");
        order.TotalAmount.ShouldBe(5_000_000m);
        order.Currency.ShouldBe("VND");
    }

    [Fact]
    public async Task The_use_case_lets_the_domain_reject_an_empty_order()
    {
        var handler = new PlaceOrderHandler(_orders);

        await Should.ThrowAsync<DomainException>(() =>
            handler.HandleAsync(new PlaceOrderCommand(Guid.CreateVersion7(), "an@example.com", [])));
    }

    [Fact]
    public async Task Confirming_payment_of_an_unknown_order_reports_not_found()
    {
        var found = await new ConfirmPaymentHandler(_orders).HandleAsync(new ConfirmPaymentCommand(Guid.NewGuid(), 1m), Ct);

        found.ShouldBeFalse();
    }

    [Fact]
    public async Task Invalid_input_is_rejected_at_the_boundary_by_the_value_objects()
    {
        var handler = new PlaceOrderHandler(_orders);

        await Should.ThrowAsync<DomainException>(() => handler.HandleAsync(
            new PlaceOrderCommand(Guid.CreateVersion7(), "not-an-email", [new PlaceOrderLine("APP-PRO2", 1, 5_000_000m)])));
        await Should.ThrowAsync<DomainException>(() => handler.HandleAsync(
            new PlaceOrderCommand(Guid.CreateVersion7(), "an@example.com", [new PlaceOrderLine("APP-PRO2", 0, 5_000_000m)])));
    }
}
