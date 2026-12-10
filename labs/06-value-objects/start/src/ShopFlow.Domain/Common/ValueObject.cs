namespace ShopFlow.Domain.Common;

/// <summary>
/// Base class for value objects that are NOT written as C# records (Khorikov / Microsoft eShop style).
/// Equality is structural: two value objects are equal when all their equality components are equal.
/// </summary>
public abstract class ValueObject : IEquatable<ValueObject>
{
    protected abstract IEnumerable<object?> GetEqualityComponents();

    // TODO Lab 06: equal when `other` has the same runtime type and the same equality components (SequenceEqual).
    public bool Equals(ValueObject? other) => throw new NotImplementedException("TODO Lab 06");

    public override bool Equals(object? obj) => obj is ValueObject other && Equals(other);

    // TODO Lab 06: combine the hash codes of all equality components (HashCode.Combine in an Aggregate).
    public override int GetHashCode() => throw new NotImplementedException("TODO Lab 06");

    public static bool operator ==(ValueObject? left, ValueObject? right) => Equals(left, right);

    public static bool operator !=(ValueObject? left, ValueObject? right) => !Equals(left, right);
}
