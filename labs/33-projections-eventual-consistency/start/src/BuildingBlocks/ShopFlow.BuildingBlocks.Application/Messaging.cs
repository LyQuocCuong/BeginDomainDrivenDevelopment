namespace ShopFlow.BuildingBlocks.Application;

// CQRS at the code level: a use case is either a COMMAND (changes state, returns as little as possible — an id or a Result)
// or a QUERY (returns data, changes nothing). Each has exactly one handler. The marker interfaces carry the result type,
// so `dispatcher.SendAsync(new PlaceOrderCommand(...))` is fully typed without the caller naming the handler.

public interface ICommand<TResult>;

public interface IQuery<TResult>;

public interface ICommandHandler<in TCommand, TResult> where TCommand : ICommand<TResult>
{
    Task<TResult> HandleAsync(TCommand command, CancellationToken ct = default);
}

public interface IQueryHandler<in TQuery, TResult> where TQuery : IQuery<TResult>
{
    Task<TResult> HandleAsync(TQuery query, CancellationToken ct = default);
}

/// <summary>The single entry point the presentation layer uses: it never knows which class handles a use case.</summary>
public interface IDispatcher
{
    Task<TResult> SendAsync<TResult>(ICommand<TResult> command, CancellationToken ct = default);

    Task<TResult> QueryAsync<TResult>(IQuery<TResult> query, CancellationToken ct = default);
}

/// <summary>
/// A step wrapped AROUND every handler (Decorator / "Russian doll"): it can act before, after, or instead of calling
/// <paramref name="next"/>. Behaviors registered first run outermost. Same idea as MediatR's IPipelineBehavior.
/// </summary>
public interface IPipelineBehavior<in TRequest, TResult>
{
    Task<TResult> HandleAsync(TRequest request, Func<Task<TResult>> next, CancellationToken ct = default);
}
