using ShopFlow.Ordering.Domain.Carts;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Domain.Tests.TestSupport;

namespace ShopFlow.Ordering.Domain.Tests.Carts;

public class CartTests
{
    private static readonly CustomerId Linh = CustomerId.New();

    [Fact]
    public void A_cart_belongs_to_a_customer_by_id_and_starts_empty()
    {
        var cart = Cart.StartFor(Linh);

        cart.CustomerId.ShouldBe(Linh);
        cart.IsEmpty.ShouldBeTrue();
    }

    [Fact]
    public void Adding_a_product_already_in_the_cart_increases_its_quantity()
    {
        var cart = Cart.StartFor(Linh);

        cart.AddItem(new Sku("IP16-128"), new Quantity(1));
        cart.AddItem(new Sku("ip16-128"), new Quantity(2));

        cart.Items.ShouldHaveSingleItem().Quantity.ShouldBe(new Quantity(3));
    }

    [Fact]
    public void Removing_a_product_takes_it_out_of_the_cart()
    {
        var cart = Cart.StartFor(Linh);
        cart.AddItem(new Sku("IP16-128"), new Quantity(1));

        cart.RemoveItem(new Sku("IP16-128"));

        cart.IsEmpty.ShouldBeTrue();
    }

    [Fact]
    public void Removing_a_product_that_is_not_in_the_cart_is_rejected() =>
        Cart.StartFor(Linh).RemoveItem(new Sku("IP16-128")).ShouldFailWith("cart.item_not_found");

    [Fact]
    public void A_cart_holds_at_most_50_different_products()
    {
        var cart = Cart.StartFor(Linh);
        for (var i = 1; i <= Cart.MaxItems; i++)
            cart.AddItem(new Sku($"SKU-{i:00}"), new Quantity(1));

        cart.AddItem(new Sku("SKU-51"), new Quantity(1)).ShouldFailWith(CartErrors.Full);
    }
}
