using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;

namespace ShopFlow.Application.Abstractions;

/// <summary>
/// A ~40-line replacement for MediatR's Send (MediatR ≥ 13 needs a license key for commercial use).
/// The only reflection happens ONCE per request type: we build a small generic "invoker" that knows the concrete
/// command and result types, cache it, and from then on every call is a plain typed method call.
/// </summary>
public sealed class Dispatcher(IServiceProvider services) : IDispatcher
{
    private static readonly ConcurrentDictionary<Type, object> Invokers = new();

    // TODO Lab 14: resolve ICommandHandler<TheCommandsRuntimeType, TResult> from `services` and call HandleAsync.
    //              Hint: build (and cache in Invokers) a CommandInvoker<TCommand, TResult> with MakeGenericType.
    public Task<TResult> SendAsync<TResult>(ICommand<TResult> command, CancellationToken ct = default) =>
        throw new NotImplementedException("TODO Lab 14");

    // TODO Lab 14: same as SendAsync, with QueryInvoker and IQueryHandler<TQuery, TResult>.
    public Task<TResult> QueryAsync<TResult>(IQuery<TResult> query, CancellationToken ct = default) =>
        throw new NotImplementedException("TODO Lab 14");

    private abstract class Invoker<TResult>
    {
        public abstract Task<TResult> InvokeAsync(object request, IServiceProvider services, CancellationToken ct);
    }

    private sealed class CommandInvoker<TCommand, TResult> : Invoker<TResult> where TCommand : ICommand<TResult>
    {
        public override Task<TResult> InvokeAsync(object request, IServiceProvider services, CancellationToken ct) =>
            services.GetRequiredService<ICommandHandler<TCommand, TResult>>().HandleAsync((TCommand)request, ct);
    }

    private sealed class QueryInvoker<TQuery, TResult> : Invoker<TResult> where TQuery : IQuery<TResult>
    {
        public override Task<TResult> InvokeAsync(object request, IServiceProvider services, CancellationToken ct) =>
            services.GetRequiredService<IQueryHandler<TQuery, TResult>>().HandleAsync((TQuery)request, ct);
    }
}
