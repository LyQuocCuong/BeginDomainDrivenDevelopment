using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.BuildingBlocks.Application.Behaviors;

/// <summary>
/// Lab 18: a concurrency conflict is EXPECTED (two people, one order) — not a crash. It becomes an ordinary failure:
/// <c>concurrency.conflict</c> → 409, and the user reloads and decides again.
/// Why not retry automatically? A retry is only safe when the WHOLE use case runs again on fresh data (new scope,
/// new DbContext) so the invariants are re-checked — never by forcing the same SaveChanges through (Break &amp; Fix).
/// </summary>
public sealed class ConcurrencyConflictBehavior<TRequest, TResult> : IPipelineBehavior<TRequest, TResult>
{
    public static readonly Error Conflict = new("concurrency.conflict",
        "Someone else changed this data at the same time. Reload it and try again.", ErrorType.Conflict);

    public async Task<TResult> HandleAsync(TRequest request, Func<Task<TResult>> next, CancellationToken ct = default)
    {
        try
        {
            return await next();
        }
        catch (ConcurrencyConflictException) when (FailureFactory.TryCreate<TResult>(Conflict, out var failure))
        {
            return failure;
        }
    }
}
