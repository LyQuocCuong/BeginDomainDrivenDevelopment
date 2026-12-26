using Microsoft.Extensions.Time.Testing;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Domain.Carts;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Infrastructure.Catalog;
using ShopFlow.Ordering.Infrastructure.Persistence;
using ShopFlow.Ordering.Application.Tests.TestSupport;

namespace ShopFlow.Ordering.Application.Tests.Orders;

public class CheckoutCartHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly InMemoryCartRepository _carts = new();
    private readonly InMemoryCustomerRepository _customers = new();
    private readonly InMemoryCatalogPrices _catalog = new();
    private readonly InMemoryOrderRepository _orders = new();

    private readonly InMemoryCouponRepository _coupons = InMemoryCouponRepository.WithDemoCoupons();

    private readonly FakeInventoryModule _inventory = new();
    private readonly InMemoryPromotionRepository _promotions = InMemoryPromotionRepository.WithDemoPromotions();

    private CheckoutCartHandler Handler() => new(_carts, _customers, _catalog, _inventory, _coupons, _promotions,
        _orders, new PricingService(), Carriers.AsRegistered(), new UnpaidOrdersPolicy(), new FakeTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)),
        new InMemoryUnitOfWork(_orders, _customers, _carts, _promotions, new RecordingDispatcher(), new(), new()));

    private async Task<Guid> CustomerWithCart(params string[] skus)
    {
        var customer = CustomerMother.Linh();
        await _customers.AddAsync(customer);
        var cart = Cart.StartFor(customer.Id);
        foreach (var sku in skus)
            cart.AddItem(new Sku(sku), new Quantity(1));
        await _carts.AddAsync(cart);
        return customer.Id.Value;
    }

    [Fact]
    public async Task Checkout_prices_the_order_from_the_catalog_not_from_the_client()
    {
        var customer = await CustomerWithCart("APP-PRO2");
        _catalog.SetPrice(new Sku("APP-PRO2"), Money.Vnd(4_800_000m));   // price changed since it was added

        var id = (await Handler().HandleAsync(new CheckoutCartCommand(customer), Ct)).ShouldSucceed();

        var order = await new GetOrderByIdHandler(new InMemoryOrderReadModel(_orders)).HandleAsync(new GetOrderByIdQuery(id), Ct);
        order!.Status.ShouldBe("AwaitingPayment");
        order.TotalAmount.ShouldBe(4_800_000m);
    }

    [Fact]
    public async Task A_first_time_buyer_gets_the_running_promotion_at_checkout()   // Lab 23
    {
        var customer = await CustomerWithCart("APP-PRO2");   // Linh, Regular, nothing paid yet

        var id = (await Handler().HandleAsync(new CheckoutCartCommand(customer), Ct)).ShouldSucceed();

        var order = await new GetOrderByIdHandler(new InMemoryOrderReadModel(_orders)).HandleAsync(new GetOrderByIdQuery(id), Ct);
        order!.Discount.ShouldBe(500_000m);   // WELCOME-VIP: 10% of 5.000.000
    }

    [Fact]
    public async Task A_returning_regular_customer_does_not_get_it()
    {
        var customer = await CustomerWithCart("APP-PRO2");
        (await _customers.GetAsync(new CustomerId(customer), Ct))!.RecordPaidOrder();

        var id = (await Handler().HandleAsync(new CheckoutCartCommand(customer), Ct)).ShouldSucceed();

        var order = await new GetOrderByIdHandler(new InMemoryOrderReadModel(_orders)).HandleAsync(new GetOrderByIdQuery(id), Ct);
        order!.Discount.ShouldBe(0m);
    }

    [Fact]
    public async Task A_percentage_and_an_amount_coupon_stack_old_and_new_field_together()   // Lab 24
    {
        var customer = await CustomerWithCart("APP-PRO2");
        (await _customers.GetAsync(new CustomerId(customer), Ct))!.RecordPaidOrder();   // no promotion

        var id = (await Handler().HandleAsync(new CheckoutCartCommand(customer, "welcome10", CouponCodes: ["giam100k"]), Ct))
            .ShouldSucceed();

        var order = await new GetOrderByIdHandler(new InMemoryOrderReadModel(_orders)).HandleAsync(new GetOrderByIdQuery(id), Ct);
        order!.Discount.ShouldBe(600_000m);   // 10% of 5.000.000, then 100.000
    }

    [Fact]
    public async Task Two_percentage_coupons_are_refused_by_the_domain()
    {
        var customer = await CustomerWithCart("APP-PRO2");
        _coupons.Add(new Coupon("XMAS15", 15m, Money.Vnd(0m), new DateOnly(2027, 1, 1)));

        (await Handler().HandleAsync(new CheckoutCartCommand(customer, CouponCodes: ["WELCOME10", "xmas15"]), Ct))
            .ShouldFailWith("coupon.same_kind");
        (await _orders.CountAwaitingPaymentAsync(new CustomerId(customer), Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task The_same_code_twice_counts_once()
    {
        var customer = await CustomerWithCart("APP-PRO2");

        (await Handler().HandleAsync(new CheckoutCartCommand(customer, "WELCOME10", CouponCodes: ["welcome10"]), Ct)).ShouldSucceed();
    }

    [Fact]
    public void More_than_five_coupon_codes_is_invalid_input() =>
        new CheckoutCartCommandValidator().Validate(new CheckoutCartCommand(Guid.CreateVersion7(),
            CouponCodes: ["A", "B", "C", "D", "E", "F"])).IsValid.ShouldBeFalse();

    [Fact]
    public async Task A_discontinued_product_stops_the_checkout()
    {
        var customer = await CustomerWithCart("IP16-128", "CASE-01");
        _catalog.Discontinue(new Sku("CASE-01"));

        (await Handler().HandleAsync(new CheckoutCartCommand(customer), Ct)).ShouldFailWith("product.not_sold");
    }

    [Fact]
    public async Task A_customer_without_a_cart_cannot_check_out()
    {
        var customer = CustomerMother.An();
        await _customers.AddAsync(customer, Ct);

        (await Handler().HandleAsync(new CheckoutCartCommand(customer.Id.Value), Ct)).ShouldFailWith(CartErrors.Empty);
    }

    // Lab 22 — the carrier is chosen by code, the strategy found by the keyed-DI factory.

    [Theory]
    [InlineData(null, null, 0)]                 // default: EcoPost, city — free from 500.000 đ
    [InlineData("fastlane", "Remote", 90_000)]
    [InlineData("CityNow", "urban", 70_000)]    // codes and zones are case-insensitive
    public async Task The_chosen_carrier_prices_the_shipping(string? carrier, string? zone, decimal expectedFee)
    {
        var customer = await CustomerWithCart("APP-PRO2");
        _catalog.SetPrice(new Sku("APP-PRO2"), Money.Vnd(4_800_000m));

        var id = (await Handler().HandleAsync(new CheckoutCartCommand(customer, Carrier: carrier, Zone: zone), Ct)).ShouldSucceed();

        (await _orders.GetAsync(new OrderId(id), Ct))!.Price!.ShippingFee.ShouldBe(Money.Vnd(expectedFee));
    }

    [Fact]
    public async Task An_unknown_carrier_is_refused_before_anything_is_saved()
    {
        var customer = await CustomerWithCart("APP-PRO2");

        (await Handler().HandleAsync(new CheckoutCartCommand(customer, Carrier: "pigeon"), Ct)).ShouldFailWith("shipping.unknown_carrier");
        (await _orders.CountAwaitingPaymentAsync(new CustomerId(customer), Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task Same_day_delivery_is_refused_outside_the_city()
    {
        var customer = await CustomerWithCart("APP-PRO2");

        (await Handler().HandleAsync(new CheckoutCartCommand(customer, Carrier: "citynow", Zone: "Remote"), Ct))
            .ShouldFailWith("shipping.zone_not_served");
    }

    [Theory]
    [InlineData("Remote", true)]
    [InlineData("suburban", true)]
    [InlineData("Moon", false)]
    [InlineData("7", false)]
    public void The_validator_accepts_only_known_zones(string zone, bool valid) =>
        new CheckoutCartCommandValidator().Validate(new CheckoutCartCommand(Guid.NewGuid(), Zone: zone)).IsValid.ShouldBe(valid);
}
