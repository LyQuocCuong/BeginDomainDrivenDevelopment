using PayGate.Sdk;
using ShopFlow.Inventory;
using ShopFlow.Inventory.Domain;
using ShopFlow.Ordering.AntiCorruption.PayGate;
using ShopFlow.Ordering.Checkout;

namespace ShopFlow.Ordering.Tests;

public class CheckoutTests
{
    // Composition: wiring the contexts together happens OUTSIDE Ordering (here: the test; later: the API host).
    private static CheckoutService Checkout(string gatewayCode)
    {
        var inventory = new InventoryOpenHostService();
        inventory.Add(new StockItem { Sku = "IP16-128", QtyOnHand = 2, QtyReserved = 1 });
        return new CheckoutService(inventory, new PayGateAdapter(new PayGateClient(gatewayCode)));
    }

    [Fact]
    public void Paying_successfully_marks_the_checkout_paid() =>
        Checkout("00").PlaceAndPay("IP16-128", 1, 25_000_000m).ShouldBe(CheckoutOutcome.Paid);

    [Fact]
    public void Ordering_more_than_available_is_rejected() =>
        Checkout("00").PlaceAndPay("IP16-128", 2, 25_000_000m).ShouldBe(CheckoutOutcome.OutOfStock);

    [Fact]
    public void A_customer_who_cancels_at_the_gateway_is_told_so() =>
        Checkout("24").PlaceAndPay("IP16-128", 1, 25_000_000m).ShouldBe(CheckoutOutcome.CancelledByCustomer);

    [Fact]
    public void A_bank_under_maintenance_means_retry_later_not_declined() =>
        Checkout("75").PlaceAndPay("IP16-128", 1, 25_000_000m).ShouldBe(CheckoutOutcome.RetryLater);
}
