using Microsoft.Extensions.DependencyInjection;
using ShopFlow.BuildingBlocks.Application.Behaviors;
using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.BuildingBlocks.Application;

/// <summary>
/// Lab 37: sends a command in a DI scope OF ITS OWN — its own DbContext, outbox and transaction, exactly like a separate
/// request. A long job must not run in one scope: the change tracker would keep every aggregate it ever loaded, and after
/// a failed save it would still hold the failed changes (and the messages that were about to go out with them).
/// </summary>
public interface IIsolatedDispatcher
{
    Task<TResult> SendInOwnScopeAsync<TResult>(ICommand<TResult> command, CancellationToken ct = default);
}

public sealed class IsolatedDispatcher(IServiceScopeFactory scopes) : IIsolatedDispatcher
{
    public async Task<TResult> SendInOwnScopeAsync<TResult>(ICommand<TResult> command, CancellationToken ct = default)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IDispatcher>().SendAsync(command, ct);
    }
}

public static class ChunkedCommands
{
    /// <summary>
    /// Lab 37: one command (= one transaction) per chunk. All or nothing is right for ONE aggregate, but a chunk is only a
    /// technical grouping: when one of its items was changed by someone else, the whole chunk is rolled back — so its
    /// items are sent again ONE BY ONE, and only the item that really conflicts is left out.
    /// </summary>
    public static async Task<IReadOnlyList<(IReadOnlyList<TItem> Items, Result<TReport> Outcome)>> SendInChunksAsync<TItem, TReport>(
        this IIsolatedDispatcher dispatcher, IEnumerable<TItem> items, int chunkSize,
        Func<IReadOnlyList<TItem>, ICommand<Result<TReport>>> commandFor, CancellationToken ct = default)
    {
        var outcomes = new List<(IReadOnlyList<TItem>, Result<TReport>)>();
        foreach (var chunk in items.Chunk(chunkSize))
        {
            var outcome = await dispatcher.SendInOwnScopeAsync(commandFor(chunk), ct);
            if (outcome.IsSuccess || chunk.Length == 1 || outcome.Error != ConcurrencyConflict.Error)
            {
                outcomes.Add((chunk, outcome));
                continue;
            }

            foreach (var item in chunk)
                outcomes.Add(([item], await dispatcher.SendInOwnScopeAsync(commandFor([item]), ct)));
        }
        return outcomes;
    }
}
