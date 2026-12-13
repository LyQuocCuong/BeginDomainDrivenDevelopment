using System.Text.RegularExpressions;
using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.SharedKernel;

/// <summary>Stock Keeping Unit, normalised to upper case: "ip16-128" and "IP16-128" are the same SKU.</summary>
public sealed partial record Sku
{
    public Sku(string value)
    {
        var normalised = Normalise(value);
        if (!Format().IsMatch(normalised))
            throw new DomainException($"'{value}' is not a valid SKU (3-20 letters, digits or dashes).");
        Value = normalised;
    }

    public string Value { get; }

    /// <summary>The same rule the constructor enforces — for input validators that must not duplicate it (Lab 15).</summary>
    public static bool IsValid(string? value) => Format().IsMatch(Normalise(value));

    private static string Normalise(string? value) => value?.Trim().ToUpperInvariant() ?? "";

    public override string ToString() => Value;

    [GeneratedRegex("^[A-Z0-9-]{3,20}$")]
    private static partial Regex Format();
}
