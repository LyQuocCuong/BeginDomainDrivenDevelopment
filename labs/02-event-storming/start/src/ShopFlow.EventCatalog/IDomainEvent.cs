namespace ShopFlow.EventCatalog;

/// <summary>Something that happened in the business and that a domain expert cares about. Always in the past tense.</summary>
public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}

/// <summary>
/// Marks a pivotal event: one of the few most significant events of the flow,
/// used to split the Event Storming timeline into phases (and later, bounded contexts).
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class PivotalAttribute : Attribute;
