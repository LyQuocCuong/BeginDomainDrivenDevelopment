namespace ShopFlow.BuildingBlocks.Application;

/// <summary>
/// Lab 18: the data changed between the moment this request READ it and the moment it tried to SAVE it — another
/// request committed first. Thrown by the unit of work (Infrastructure translates its own exception, e.g. EF Core's
/// DbUpdateConcurrencyException, so Application never depends on EF).
/// </summary>
public sealed class ConcurrencyConflictException(string message, Exception? inner = null) : Exception(message, inner);
