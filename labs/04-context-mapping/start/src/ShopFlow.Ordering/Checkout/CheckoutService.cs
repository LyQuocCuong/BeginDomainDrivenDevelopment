using PayGate.Sdk;
using ShopFlow.Inventory;

namespace ShopFlow.Ordering.Checkout;

// TODO Lab 04:
//  1. Ordering conforms to Inventory's internal model (StockItem.QtyOnHand - QtyReserved). Depend on the published
//     contract instead (IStockAvailability / StockAvailabilityV1).
//  2. Ordering speaks the payment vendor's language (vnp_ResponseCode, "00", amount x100). Put an
//     Anti-Corruption Layer (namespace ShopFlow.Ordering.AntiCorruption) in between that translates to Ordering terms.
public sealed class CheckoutService(InventoryApi inventory, PayGateClient payGate)
{
    public string PlaceAndPay(string sku, int quantity, decimal unitPrice)
    {
        var item = inventory.GetStockItem(sku);
        if (item is null || item.QtyOnHand - item.QtyReserved < quantity)
            return "OutOfStock";

        var amount = quantity * unitPrice;
        var response = payGate.Pay(Guid.NewGuid().ToString("N"), (long)(amount * 100));

        // Support asks every day: "the customer says they cancelled, why does it say failed?"
        return response.vnp_ResponseCode == "00" ? "Paid" : "PaymentFailed";
    }
}
