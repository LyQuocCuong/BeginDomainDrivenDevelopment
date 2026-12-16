namespace ShopFlow.BuildingBlocks.Domain;

/// <summary>
/// Non-generic view of an aggregate root's recorded events, so the Unit of Work can collect them from every saved
/// aggregate without knowing its id type (Lab 16).
/// </summary>
public interface IHasDomainEvents
{
    IReadOnlyCollection<IDomainEvent> DomainEvents { get; }

    IReadOnlyList<IDomainEvent> PullDomainEvents();
}
