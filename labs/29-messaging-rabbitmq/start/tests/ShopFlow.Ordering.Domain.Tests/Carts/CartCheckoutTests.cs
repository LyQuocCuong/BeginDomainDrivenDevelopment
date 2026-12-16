using ShopFlow.Ordering.Domain.Carts;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Domain.Tests.TestSupport;

namespace ShopFlow.Ordering.Domain.Tests.Carts;

public class CartCheckoutTests
{
    private static readonly CustomerId Linh = CustomerId.New();
    private static readonly Email LinhEmail = new("linh@example.com");

    private static readonly PriceList Today = new(new Dictionary<Sku, Money>
    {
        [new Sku("IP16-128")] = Money.Vnd(25_000_000m),
        [new Sku("APP-PRO2")] = Money.Vnd(5_000_000m),
    });

    private static Cart CartWith(params (string Sku, int Quantity)[] items)
    {
        var cart = Cart.StartFor(Linh);
        foreach (var (sku, quantity) in items)
            cart.AddItem(new Sku(sku), new Quantity(quantity));
        return cart;
    }

    [Fact]
    public void Checking_out_creates_a_draft_order_for_the_cart_owner_priced_from_the_catalog()
    {
        var order = CartWith(("IP16-128", 1), ("APP-PRO2", 2)).Checkout(LinhEmail, Today).ShouldSucceed();

        order.Status.ShouldBe(OrderStatus.Draft);
        order.CustomerId.ShouldBe(Linh);
        order.Lines.Count.ShouldBe(2);
        order.TotalAmount.ShouldBe(Money.Vnd(35_000_000m));
    }

    [Fact]
    public void An_empty_cart_cannot_be_checked_out() =>
        Cart.StartFor(Linh).Checkout(LinhEmail, Today).ShouldFailWith(CartErrors.Empty);

    [Fact]
    public void A_product_that_is_no_longer_sold_stops_the_checkout() =>
        CartWith(("CASE-01", 1)).Checkout(LinhEmail, Today).ShouldFailWith("product.not_sold");

    [Fact]
    public void Checking_out_does_not_empty_the_cart_in_the_same_transaction()
    {
        var cart = CartWith(("IP16-128", 1));

        cart.Checkout(LinhEmail, Today);

        cart.IsEmpty.ShouldBeFalse();   // emptied later, on OrderPlaced (Lab 12)
    }

    [Fact]
    public void The_factory_relies_on_the_order_s_own_invariants_a_cart_of_21_products_cannot_become_one_order()
    {
        var cart = Cart.StartFor(Linh);
        var prices = new Dictionary<Sku, Money>();
        for (var i = 1; i <= 21; i++)
        {
            cart.AddItem(new Sku($"SKU-{i:00}"), new Quantity(1));
            prices[new Sku($"SKU-{i:00}")] = Money.Vnd(1_000m);
        }

        cart.Checkout(LinhEmail, new PriceList(prices)).ShouldFailWith(OrderErrors.TooManyLines);
    }
}
