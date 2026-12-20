using Microsoft.Extensions.Time.Testing;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Infrastructure.Persistence;
using ShopFlow.Ordering.Application.Tests.TestSupport;

namespace ShopFlow.Ordering.Application.Tests.Orders;

public class PlaceOrderHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly InMemoryOrderRepository _orders = new();
    private readonly InMemoryCustomerRepository _customers = new();
    private readonly InMemoryCouponRepository _coupons = InMemoryCouponRepository.WithDemoCoupons();
    private readonly RecordingDispatcher _events = new();
    private readonly InMemoryPromotionRepository _promotions = InMemoryPromotionRepository.WithDemoPromotions();
    private InMemoryUnitOfWork UnitOfWork() => new(_orders, _customers, new InMemoryCartRepository(), _promotions, _events, new(), new());
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero));

    private readonly FakeInventoryModule _inventory = new();

    private PlaceOrderHandler Handler() =>
        new(_orders, _customers, _coupons, _promotions, _inventory, new PricingService(), new UnpaidOrdersPolicy(), _clock, UnitOfWork());

    private async Task<Guid> Registered(MembershipTier? tier = null)
    {
        var customer = CustomerMother.Linh(tier);
        await _customers.AddAsync(customer);
        return customer.Id.Value;
    }

    [Fact]
    public async Task Placing_an_order_stores_it_awaiting_payment_with_its_price()
    {
        var id = (await Handler().HandleAsync(new PlaceOrderCommand(await Registered(), [new PlaceOrderLine("APP-PRO2", 1, 5_000_000m)]), Ct)).ShouldSucceed();

        var order = await new GetOrderByIdHandler(new InMemoryOrderReadModel(_orders)).HandleAsync(new GetOrderByIdQuery(id), Ct);
        order.ShouldNotBeNull();
        order.Status.ShouldBe("AwaitingPayment");
        order.TotalAmount.ShouldBe(5_000_000m);
        order.Discount.ShouldBe(500_000m);          // Lab 23: Linh is a first-time buyer → WELCOME-VIP 10%
        order.AmountDue.ShouldBe(4_500_000m);       // free shipping
        order.Currency.ShouldBe("VND");
        order.CustomerEmail.ShouldBe("linh@example.com");
    }

    [Fact]
    public async Task A_gold_member_stacks_her_tier_the_promotion_and_a_coupon_in_order()   // Lab 24
    {
        var id = (await Handler().HandleAsync(new PlaceOrderCommand(await Registered(MembershipTier.Gold),
            [new PlaceOrderLine("APP-PRO2", 1, 5_000_000m)], "welcome10"), Ct)).ShouldSucceed();

        var order = await new GetOrderByIdHandler(new InMemoryOrderReadModel(_orders)).HandleAsync(new GetOrderByIdQuery(id), Ct);
        // 5.000.000 −5% Gold = 4.750.000 −10% WELCOME-VIP = 4.275.000 −10% WELCOME10 = 3.847.500
        order!.Discount.ShouldBe(1_152_500m);
        order.AmountDue.ShouldBe(3_847_500m);
    }

    [Fact]
    public async Task The_use_case_lets_the_domain_reject_an_empty_order() =>
        (await Handler().HandleAsync(new PlaceOrderCommand(await Registered(), []), Ct)).ShouldFailWith(OrderErrors.Empty);

    [Fact]
    public async Task An_unknown_customer_cannot_order() =>
        (await Handler().HandleAsync(new PlaceOrderCommand(Guid.CreateVersion7(), [new PlaceOrderLine("APP-PRO2", 1, 1m)]), Ct))
            .ShouldFailWith(CustomerErrors.NotFound);

    [Fact]
    public async Task An_expired_coupon_is_rejected_by_the_domain() =>
        (await Handler().HandleAsync(
            new PlaceOrderCommand(await Registered(), [new PlaceOrderLine("APP-PRO2", 1, 5_000_000m)], "BLACKFRIDAY"), Ct))
            .ShouldFailWith("coupon.expired");

    [Fact]
    public async Task An_unknown_coupon_is_reported_as_such() =>
        (await Handler().HandleAsync(
            new PlaceOrderCommand(await Registered(), [new PlaceOrderLine("APP-PRO2", 1, 5_000_000m)], "NOPE"), Ct))
            .ShouldFailWith("coupon.unknown");

    [Fact]
    public async Task A_fourth_unpaid_order_is_refused()
    {
        var customer = await Registered();
        for (var i = 0; i < UnpaidOrdersPolicy.MaxUnpaidOrders; i++)
            await Handler().HandleAsync(new PlaceOrderCommand(customer, [new PlaceOrderLine("CASE-01", 1, 150_000m)]), Ct);

        var fourth = await Handler().HandleAsync(new PlaceOrderCommand(customer, [new PlaceOrderLine("CASE-01", 1, 150_000m)]), Ct);

        fourth.ShouldFailWith(OrderErrors.TooManyUnpaidOrders);
        (await _orders.CountAwaitingPaymentAsync(new CustomerId(customer), Ct)).ShouldBe(UnpaidOrdersPolicy.MaxUnpaidOrders);
    }

    [Fact]
    public async Task Malformed_input_is_still_an_exception_from_the_value_objects() =>
        await Should.ThrowAsync<DomainException>(async () => await Handler().HandleAsync(
            new PlaceOrderCommand(await Registered(), [new PlaceOrderLine("APP-PRO2", 0, 5_000_000m)])));

    [Fact]
    public async Task Confirming_payment_of_an_unknown_order_reports_not_found() =>
        (await new ConfirmPaymentHandler(_orders, UnitOfWork()).HandleAsync(new ConfirmPaymentCommand(Guid.NewGuid(), 1m), Ct))
            .ShouldFailWith(OrderErrors.NotFound);

    [Fact]
    public async Task A_refused_command_is_neither_saved_nor_announced()
    {
        var customer = await Registered();

        (await Handler().HandleAsync(new PlaceOrderCommand(customer, [new PlaceOrderLine("GIFT-CARD", 1, 0m)]), Ct))
            .ShouldFailWith(OrderErrors.ZeroTotal);

        (await _orders.CountAwaitingPaymentAsync(new CustomerId(customer), Ct)).ShouldBe(0);
        _events.Dispatched.ShouldBeEmpty();
    }

    [Fact]
    public async Task Paying_twice_is_a_conflict_not_a_crash()
    {
        var id = (await Handler().HandleAsync(new PlaceOrderCommand(await Registered(), [new PlaceOrderLine("APP-PRO2", 1, 5_000_000m)]), Ct))
            .ShouldSucceed();
        var pay = new ConfirmPaymentHandler(_orders, UnitOfWork());
        (await pay.HandleAsync(new ConfirmPaymentCommand(id, 4_500_000m), Ct)).ShouldSucceed();   // WELCOME-VIP 10% (Lab 23)

        var again = await pay.HandleAsync(new ConfirmPaymentCommand(id, 4_500_000m), Ct);

        again.ShouldFailWith(OrderErrors.NotAwaitingPayment);
        again.Error.Type.ShouldBe(ErrorType.Conflict);
    }
}
