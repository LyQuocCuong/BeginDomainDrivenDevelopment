using System.Text.RegularExpressions;
using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.SharedKernel;

/// <summary>Stock Keeping Unit, normalised to upper case: "ip16-128" and "IP16-128" are the same SKU.</summary>
public sealed partial record Sku
{
    public Sku(string value)
    {
        // TODO Lab 06: trim + ToUpperInvariant (null → ""), reject anything that does not match Format(),
        //              then assign Value.
        throw new NotImplementedException("TODO Lab 06");
    }

    public string Value { get; }

    public override string ToString() => Value;

    [GeneratedRegex("^[A-Z0-9-]{3,20}$")]
    private static partial Regex Format();
}
