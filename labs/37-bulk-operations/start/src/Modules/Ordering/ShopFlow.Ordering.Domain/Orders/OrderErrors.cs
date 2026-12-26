using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Orders;

/// <summary>
/// Catalog of the EXPECTED ways an order command can be refused. The codes are a contract with the clients
/// (the storefront shows a translated message per code) — never rename one casually.
/// </summary>
public static class OrderErrors
{
    public static Error CannotModifyLines(OrderStatus status) =>
        new("order.lines_locked", $"The lines of an order that is {status} can no longer be changed.");

    public static Error CurrencyMismatch(Currency expected, Currency actual) =>
        Error.Validation("order.currency_mismatch", $"This order is priced in {expected}, not {actual}.");

    public static Error SkuAtDifferentPrice(Sku sku) =>
        Error.Validation("order.sku_different_price", $"{sku} is already in the order at a different price.");

    public static readonly Error TooManyLines =
        Error.Validation("order.too_many_lines", $"An order can have at most {Order.MaxLines} lines.");

    public static Error LineNotFound(Sku sku) => Error.NotFound("order.line_not_found", $"The order has no line for {sku}.");

    public static readonly Error Empty = Error.Validation("order.empty", "An order needs at least one line to be placed.");

    public static readonly Error ZeroTotal = Error.Validation("order.zero_total", "An order with a total of zero cannot be placed.");

    public static readonly Error NotAwaitingPayment = new("order.not_awaiting_payment", "Only an order awaiting payment can be paid.");

    public static Error AmountMismatch(Money due, Money received) =>
        Error.Validation("order.amount_mismatch", $"The amount received ({received}) must match the amount due ({due}).");

    public static readonly Error NotPaid = new("order.not_paid", "Only a paid order can be packed.");

    // Lab 21: fulfilment and returns.
    public static readonly Error NotPacked = new("order.not_packed", "Only a packed order can be shipped.");

    public static readonly Error NotShipped = new("order.not_shipped", "Only a shipped order can be delivered.");

    public static readonly Error NotDelivered = new("order.not_delivered", "Only a delivered order can be returned.");

    public static readonly Error NoReturnRequested = new("order.no_return_requested", "The customer has not asked to return this order.");

    public static readonly Error ReasonRequired = Error.Validation("order.reason_required", "A reason is required.");

    public static readonly Error AlreadyPaid = new("order.already_paid", "A paid order cannot be cancelled; it must be refunded or returned.");

    public static Error NotRefundable(OrderStatus status) =>
        new("order.not_refundable", $"An order that is {status} cannot be refunded.");

    public static readonly Error RefundNotPositive = Error.Validation("order.refund_not_positive", "A refund must be above zero.");

    public static Error RefundExceedsPaid(Money refundable) =>
        new("order.refund_exceeds_paid", $"At most {refundable} can still be refunded on this order.");

    // Lab 26: the overdue job may only cancel an order whose payment window has passed.
    public static Error NotOverdue(DateTimeOffset? dueAt) => new("order.not_overdue", dueAt is { } due
        ? $"The payment is due until {due:yyyy-MM-dd HH:mm} UTC; the order cannot be cancelled automatically yet."
        : "The order has no placement time; it is never cancelled automatically.");

    // Lab 37
    public static readonly Error NotArchivable = new("order.not_archivable",
        $"Only an order closed (delivered, cancelled, refunded) and older than {ArchivableOrder.YearsKept} years can be archived.");

    public static readonly Error AlreadyCancelled = new("order.already_cancelled", "The order is already cancelled.");

    public static readonly Error NotFound = Error.NotFound("order.not_found", "The order does not exist.");

    public static readonly Error TooManyUnpaidOrders = new("order.too_many_unpaid",
        $"You already have {UnpaidOrdersPolicy.MaxUnpaidOrders} orders awaiting payment. Please pay or cancel one first.");

    public static Error CouponUnknown(string code) => Error.Validation("coupon.unknown", $"There is no coupon {code}.");

    public static Error CouponExpired(Coupon coupon) =>
        Error.Validation("coupon.expired", $"Coupon {coupon.Code} expired on {coupon.ValidUntil:yyyy-MM-dd}.");

    // Lab 24: one percentage coupon and one amount coupon may stack — never two of the same kind.
    public static Error CouponsOfSameKind(CouponKind kind) =>
        Error.Validation("coupon.same_kind", $"Only one {kind} coupon can be used per order.");

    public static Error CouponMinimumNotReached(Coupon coupon) =>
        Error.Validation("coupon.minimum_not_reached", $"Coupon {coupon.Code} needs a subtotal of at least {coupon.MinimumSubtotal}.");

    public static Error ProductNotSold(Sku sku) => Error.Validation("product.not_sold", $"{sku} is no longer sold.");

    /// <summary>Lab 27: Inventory (asked through its public contract) cannot serve the quantity right now.</summary>
    public static Error OutOfStock(string sku, int requested, int available) =>
        new("order.out_of_stock", $"Only {available} unit(s) of {sku} in stock, {requested} requested.");
}
