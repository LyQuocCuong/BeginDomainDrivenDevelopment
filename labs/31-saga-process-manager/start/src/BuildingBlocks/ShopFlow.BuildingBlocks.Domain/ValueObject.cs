namespace ShopFlow.BuildingBlocks.Domain;

/// <summary>
/// Base class for value objects that are NOT written as C# records (Khorikov / Microsoft eShop style).
/// Equality is structural: two value objects are equal when all their equality components are equal.
/// Records give you this for free; this class shows what the compiler generates and lets you choose the components
/// (e.g. ignore a field, compare case-insensitively, compare collections element by element).
/// </summary>
public abstract class ValueObject : IEquatable<ValueObject>
{
    protected abstract IEnumerable<object?> GetEqualityComponents();

    public bool Equals(ValueObject? other) =>
        other is not null && other.GetType() == GetType() &&
        GetEqualityComponents().SequenceEqual(other.GetEqualityComponents());

    public override bool Equals(object? obj) => obj is ValueObject other && Equals(other);

    public override int GetHashCode() =>
        GetEqualityComponents().Aggregate(17, (hash, component) => HashCode.Combine(hash, component));

    public static bool operator ==(ValueObject? left, ValueObject? right) => Equals(left, right);

    public static bool operator !=(ValueObject? left, ValueObject? right) => !Equals(left, right);
}
