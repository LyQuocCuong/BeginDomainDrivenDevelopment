namespace ShopFlow.Ordering;

/// <summary>
/// Thrown when a business rule of Ordering is broken. The message is a sentence a domain expert understands
/// (compare with the legacy "ERR_02"). Lab 13 replaces exceptions with a Result type for expected failures.
/// </summary>
public sealed class OrderingRuleViolation(string rule) : Exception(rule);
