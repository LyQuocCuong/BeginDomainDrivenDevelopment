using Microsoft.Extensions.Time.Testing;
using ShopFlow.Application.Ordering;
using ShopFlow.Domain.Carts;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.SharedKernel;
using ShopFlow.Infrastructure.Catalog;
using ShopFlow.Infrastructure.Persistence;
using ShopFlow.Application.Tests.TestSupport;

namespace ShopFlow.Application.Tests.Ordering;

public class CheckoutCartHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly InMemoryCartRepository _carts = new();
    private readonly InMemoryCustomerRepository _customers = new();
    private readonly InMemoryCatalogPrices _catalog = new();
    private readonly InMemoryOrderRepository _orders = new();

    private CheckoutCartHandler Handler() => new(_carts, _customers, _catalog, InMemoryCouponRepository.WithDemoCoupons(),
        _orders, new PricingService(), new UnpaidOrdersPolicy(), new FakeTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)),
        new InMemoryUnitOfWork(_orders, _customers, _carts, new RecordingDispatcher()));

    private async Task<Guid> CustomerWithCart(params string[] skus)
    {
        var customer = Customer.Register("Tran Linh", new Email("linh@example.com"));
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
    public async Task A_discontinued_product_stops_the_checkout()
    {
        var customer = await CustomerWithCart("IP16-128", "CASE-01");
        _catalog.Discontinue(new Sku("CASE-01"));

        (await Handler().HandleAsync(new CheckoutCartCommand(customer), Ct)).ShouldFailWith("product.not_sold");
    }

    [Fact]
    public async Task A_customer_without_a_cart_cannot_check_out()
    {
        var customer = Customer.Register("Nguyen An", new Email("an@example.com"));
        await _customers.AddAsync(customer, Ct);

        (await Handler().HandleAsync(new CheckoutCartCommand(customer.Id.Value), Ct)).ShouldFailWith(CartErrors.Empty);
    }
}
