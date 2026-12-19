namespace ShopFlow.Inventory.Contracts;

// Lab 35 — IInventoryModule OVER THE WIRE. In the monolith Ordering called the module in process; once Inventory runs as
// its own service the same question travels as HTTP. The types are the contract's own records (primitives only), so
// both sides compile against ONE definition, and the routes are versioned like every public API (Lab 19): a breaking
// change is a /v2 next to /v1, never an edit of /v1. Additive changes only — a new optional field, never a renamed one.

public static class InventoryRoutes
{
    /// <summary><c>POST</c> an <see cref="AvailabilityRequest"/> → an <see cref="AvailabilityReply"/>.</summary>
    public const string Availability = "/api/v1/inventory/availability";

    /// <summary><c>GET</c> → a <see cref="StockLevel"/>, or 404 when Inventory does not track the SKU.</summary>
    public static string StockLevelOf(string sku) => $"/api/v1/inventory/{Uri.EscapeDataString(sku)}";
}

public sealed record AvailabilityRequest(IReadOnlyList<RequestedItem> Items);

/// <summary>An empty list = everything can be served right now.</summary>
public sealed record AvailabilityReply(IReadOnlyList<StockShortage> Shortages);
