namespace ShopFlow.Domain.Common;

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

    // TODO Lab 07: equal when `other` is not null and is the same instance, or has the same runtime type and Id.
    public bool Equals(Entity<TId>? other) => throw new NotImplementedException("TODO Lab 07");

    public override bool Equals(object? obj) => obj is Entity<TId> other && Equals(other);

    // Only the identity: attributes change over time, the hash code must not.
    // TODO Lab 07: combine the runtime type and the Id (never the mutable attributes).
    public override int GetHashCode() => throw new NotImplementedException("TODO Lab 07");

    public static bool operator ==(Entity<TId>? left, Entity<TId>? right) => Equals(left, right);

    public static bool operator !=(Entity<TId>? left, Entity<TId>? right) => !Equals(left, right);
}
