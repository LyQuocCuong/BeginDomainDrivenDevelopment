using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.SharedKernel;

/// <summary>
/// How many units of a SKU. A class record (not a struct) on purpose: `default(Quantity)` of a struct would be 0
/// and skip the constructor's validation.
/// </summary>
public sealed record Quantity
{
    public const int Max = 999;

    public Quantity(int value)
    {
        // TODO Lab 06: a value outside 1..Max is a DomainException; otherwise assign Value.
        throw new NotImplementedException("TODO Lab 06");
    }

    public int Value { get; }

    // TODO Lab 06: return a NEW Quantity (the constructor re-checks the maximum).
    public Quantity Add(Quantity other) => throw new NotImplementedException("TODO Lab 06");

    public override string ToString() => Value.ToString();
}
