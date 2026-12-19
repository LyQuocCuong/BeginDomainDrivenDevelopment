namespace ShopFlow.BuildingBlocks.Domain;

/// <summary>A business rule was broken. The message is a sentence a domain expert understands.</summary>
public class DomainException(string message) : Exception(message);
