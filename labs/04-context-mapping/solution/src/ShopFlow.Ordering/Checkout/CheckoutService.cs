using ShopFlow.Inventory.Contracts;
using ShopFlow.Ordering.Payments;

namespace ShopFlow.Ordering.Checkout;

public enum CheckoutOutcome
{
    Paid,
    OutOfStock,
    CancelledByCustomer,
    PaymentDeclined,
    UnderReview,
    RetryLater,
}

/// <summary>
/// Ordering talks to Inventory through its Published Language and to payments through its own port.
/// Neither Inventory's internal model nor the vendor's codes appear here.
/// </summary>
public sealed class CheckoutService(IStockAvailability stock, IPaymentGateway payments)
{
    public CheckoutOutcome PlaceAndPay(string sku, int quantity, decimal unitPrice)
    {
        var availability = stock.GetAvailability(sku);
        if (availability is null || availability.AvailableQuantity < quantity)
            return CheckoutOutcome.OutOfStock;

        var payment = payments.Charge(Guid.NewGuid(), quantity * unitPrice);

        return payment.Outcome switch
        {
            PaymentOutcome.Approved => CheckoutOutcome.Paid,
            PaymentOutcome.CancelledByCustomer => CheckoutOutcome.CancelledByCustomer,
            PaymentOutcome.HeldForReview => CheckoutOutcome.UnderReview,
            _ when payment.IsRetryable => CheckoutOutcome.RetryLater,
            _ => CheckoutOutcome.PaymentDeclined,
        };
    }
}
