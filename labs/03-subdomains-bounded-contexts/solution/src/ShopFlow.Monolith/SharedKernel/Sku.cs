namespace ShopFlow.SharedKernel;

/// <summary>
/// Stock Keeping Unit: the ONLY concept shared by every context (a tiny Shared Kernel, see Lab 04).
/// Each context keeps its own data about the item; they correlate through the SKU.
/// </summary>
public readonly record struct Sku
{
    public Sku(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("A SKU cannot be empty.", nameof(value));
        Value = value.Trim().ToUpperInvariant();
    }

    public string Value { get; }

    public override string ToString() => Value;
}
