namespace ShopFlow.BuildingBlocks.Domain;

/// <summary>
/// Base class for entities: objects with an identity that runs through their whole life cycle.
/// Two entities are the same when they are the same type with the same Id — whatever their other attributes say,
/// and even when they are two different instances in memory (loaded twice, deserialised, …).
/// </summary>
/// <typeparam name="TId">A strongly-typed id such as <c>OrderId</c>, never a raw Guid.</typeparam>
public abstract class Entity<TId> : IEquatable<Entity<TId>>
    where TId : struct, IEquatable<TId>
{
    protected Entity(TId id)
    {
        if (id.Equals(default))
            throw new DomainException($"{GetType().Name} needs an identity.");
        Id = id;
    }

    public TId Id { get; }

    public bool Equals(Entity<TId>? other) =>
        other is not null &&
        (ReferenceEquals(this, other) || (other.GetType() == GetType() && Id.Equals(other.Id)));

    public override bool Equals(object? obj) => obj is Entity<TId> other && Equals(other);

    // Only the identity: attributes change over time, the hash code must not.
    public override int GetHashCode() => HashCode.Combine(GetType(), Id);

    public static bool operator ==(Entity<TId>? left, Entity<TId>? right) => Equals(left, right);

    public static bool operator !=(Entity<TId>? left, Entity<TId>? right) => !Equals(left, right);
}
