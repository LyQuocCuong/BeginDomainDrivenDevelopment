using ShopFlow.Bootstrapper.Strangler;

namespace ShopFlow.Bootstrapper;

/// <summary>
/// Lab 35 — WHERE Inventory runs is a deployment decision, not a code change: the same module, in this process
/// (the modular monolith, default) or behind the network (the Inventory service, when <c>Inventory:BaseAddress</c> is
/// set). Ordering does not know which — it only ever saw <c>IInventoryModule</c> and Inventory's message contract.
/// </summary>
public sealed record InventoryDeployment(Uri? ServiceAddress)
{
    public const string Section = "Inventory";

    public bool IsRemote => ServiceAddress is not null;

    public static InventoryDeployment From(IConfiguration configuration, bool hasMessageBroker)
    {
        var address = configuration[$"{Section}:BaseAddress"] is { Length: > 0 } url ? new Uri(url) : null;
        var deployment = new InventoryDeployment(address);
        if (!deployment.IsRemote) return deployment;

        // Fail at START-UP, loudly, rather than at the first order, silently.
        // TODO Lab 35 (4): a remote Inventory without a message broker (!hasMessageBroker) must refuse to start —
        //   InvalidOperationException whose message says "no message broker": who would carry ReserveStock?

        if (configuration.GetSection(StranglerOptions.Section).Get<StranglerOptions>() is { LegacyBaseAddress: not null, Stock: Owner.New })
            throw new InvalidOperationException(
                "The strangler facade's stock gate (Lab 34, Strangler:Stock = New) holds stock IN PROCESS; with Inventory " +
                "as a separate service set Strangler:Stock to Legacy, or give the gate an HTTP API to hold stock first.");

        return deployment;
    }
}
