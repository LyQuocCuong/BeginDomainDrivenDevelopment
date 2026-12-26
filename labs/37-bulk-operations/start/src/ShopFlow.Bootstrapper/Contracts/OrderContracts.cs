namespace ShopFlow.Bootstrapper.Contracts;

// Lab 19 — the PUBLIC contract of the HTTP API, versioned with it (/api/v1). Deliberately separate from the
// application commands: renaming a command property must not break a mobile app, and a client must never be able to
// set something the server decides (later: the customer id comes from the login, not from the body).

public sealed record PlaceOrderRequest(Guid CustomerId, IReadOnlyList<PlaceOrderLineRequest>? Lines, string? CouponCode);

public sealed record PlaceOrderLineRequest(string Sku, int Quantity, decimal UnitPrice);

public sealed record ConfirmPaymentRequest(decimal AmountReceived);

public sealed record RefundRequest(decimal Amount, string Reason);

/// <summary>Lab 26 — back office: the agent cancelling and why (the customer receives the reason).</summary>
public sealed record SupportCancelRequest(string? AgentId, string? Reason);

/// <summary>Lab 26 — the customer cancelling her own order; the reason is optional.</summary>
public sealed record CustomerCancelRequest(string? Reason);

// Lab 24: CouponCodes is ADDED (optional) — old clients that send only couponCode keep working, no /api/v2 needed.
public sealed record CheckoutRequest(string? CouponCode, string? Carrier = null, string? Zone = null,
    IReadOnlyList<string>? CouponCodes = null);

/// <summary>Lab 37 — a marketplace's file: the orders it sold for us. CustomerId = the marketplace's account at ShopFlow.</summary>
public sealed record MarketplaceFileRequest(string Marketplace, Guid CustomerId, IReadOnlyList<MarketplaceOrderRequest>? Orders);

public sealed record MarketplaceOrderRequest(string OrderNo, string BuyerEmail, IReadOnlyList<PlaceOrderLineRequest>? Lines);

public sealed record CreatedResponse(Guid Id);
