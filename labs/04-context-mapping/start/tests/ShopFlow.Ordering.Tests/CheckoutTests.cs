using PayGate.Sdk;
using ShopFlow.Inventory;
using ShopFlow.Inventory.Domain;
using ShopFlow.Ordering.Checkout;

namespace ShopFlow.Ordering.Tests;

// TODO Lab 04: once CheckoutService depends on IStockAvailability + IPaymentGateway, rewrite these tests
// (see README § 🛠️) and add tests for the payment translator: "24" must become "cancelled by customer", etc.
public class CheckoutTests
{
    private static CheckoutService Checkout(string gatewayCode)
    {
        var inventory = new InventoryApi();
        inventory.Add(new StockItem { Sku = "IP16-128", QtyOnHand = 2, QtyReserved = 1 });
        return new CheckoutService(inventory, new PayGateClient(gatewayCode));
    }

    [Fact]
    public void Paying_successfully_marks_the_checkout_paid() =>
        Checkout("00").PlaceAndPay("IP16-128", 1, 25_000_000m).ShouldBe("Paid");

    [Fact]
    public void Ordering_more_than_available_is_rejected() =>
        Checkout("00").PlaceAndPay("IP16-128", 2, 25_000_000m).ShouldBe("OutOfStock");

    [Fact]
    public void Today_a_customer_cancellation_looks_like_a_generic_failure() =>
        Checkout("24").PlaceAndPay("IP16-128", 1, 25_000_000m).ShouldBe("PaymentFailed");
}
