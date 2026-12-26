namespace ShopFlow.Bootstrapper.Strangler;

/// <summary>
/// Lab 34 — the STRANGLER FIG: the new host becomes the front door of the legacy API. Old clients (the mobile app, the
/// warehouse screen, the marketplace connector) keep calling the same URLs; behind the door, one CAPABILITY at a time
/// moves from the legacy app to the new modules. Configuration ("Strangler" section):
/// <code>"Strangler": { "LegacyBaseAddress": "http://localhost:5080", "Stock": "New" }</code>
/// No LegacyBaseAddress → no facade at all (the new API alone, as in the labs before).
/// </summary>
public sealed class StranglerOptions
{
    public const string Section = "Strangler";

    /// <summary>Where the legacy app runs (Lab 00: http://localhost:5080).</summary>
    public Uri? LegacyBaseAddress { get; set; }

    /// <summary>
    /// Who owns the STOCK capability — its reads (GET /api/products: "stock") AND its writes (the two doors that take
    /// stock: POST /api/orders, POST /api/import/marketplace-orders, and the cancel that gives it back). Reads and
    /// writes of the same data move TOGETHER: half-moved data has two truths.
    /// </summary>
    public Owner Stock { get; set; } = Owner.Legacy;
}

/// <summary>Where a capability lives today. Flipping it is the whole "migration" of that capability.</summary>
public enum Owner
{
    /// <summary>Everything is forwarded to the legacy app, untouched: the facade is transparent.</summary>
    Legacy,

    /// <summary>The new modules decide; the legacy app keeps what it still owns (orders, prices, addresses…).</summary>
    New,
}
