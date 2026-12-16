using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.SharedKernel;

/// <summary>
/// How many units of a SKU. A class record (not a struct) on purpose: `default(Quantity)` of a struct would be 0
/// and skip the constructor's validation.
/// </summary>
public sealed record Quantity
{
    public const int Max = 999;

    public Quantity(int value)
    {
        if (!IsValid(value))
            throw new DomainException($"A quantity must be between 1 and {Max}.");
        Value = value;
    }

    public int Value { get; }

    public static bool IsValid(int value) => value is >= 1 and <= Max;

    public Quantity Add(Quantity other) => new(Value + other.Value);

    public override string ToString() => Value.ToString();
}
