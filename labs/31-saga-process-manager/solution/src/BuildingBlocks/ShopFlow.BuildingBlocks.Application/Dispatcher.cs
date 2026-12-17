using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;

namespace ShopFlow.BuildingBlocks.Application;

/// <summary>
/// A ~40-line replacement for MediatR's Send (MediatR ≥ 13 needs a license key for commercial use).
/// Lab 15: the handler call is wrapped in the registered pipeline behaviors (logging, validation…).
/// The only reflection happens ONCE per request type: we build a small generic "invoker" that knows the concrete
/// command and result types, cache it, and from then on every call is a plain typed method call.
/// </summary>
public sealed class Dispatcher(IServiceProvider services) : IDispatcher
{
    private static readonly ConcurrentDictionary<Type, object> Invokers = new();

    public Task<TResult> SendAsync<TResult>(ICommand<TResult> command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var invoker = (Invoker<TResult>)Invokers.GetOrAdd(command.GetType(),
            type => Activator.CreateInstance(typeof(CommandInvoker<,>).MakeGenericType(type, typeof(TResult)))!);
        return invoker.InvokeAsync(command, services, ct);
    }

    public Task<TResult> QueryAsync<TResult>(IQuery<TResult> query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var invoker = (Invoker<TResult>)Invokers.GetOrAdd(query.GetType(),
            type => Activator.CreateInstance(typeof(QueryInvoker<,>).MakeGenericType(type, typeof(TResult)))!);
        return invoker.InvokeAsync(query, services, ct);
    }

    private static class Pipeline
    {
        /// <summary>
        /// Wraps the handler call in every IPipelineBehavior&lt;TRequest, TResult&gt;, innermost last:
        /// behaviors [Logging, Validation] → Logging(Validation(handler)).
        /// </summary>
        public static Task<TResult> Run<TRequest, TResult>(TRequest request, IServiceProvider services,
            Func<Task<TResult>> handler, CancellationToken ct)
        {
            var next = handler;
            foreach (var behavior in services.GetServices<IPipelineBehavior<TRequest, TResult>>().Reverse())
            {
                var inner = next;
                next = () => behavior.HandleAsync(request, inner, ct);
            }
            return next();
        }
    }

    private abstract class Invoker<TResult>
    {
        public abstract Task<TResult> InvokeAsync(object request, IServiceProvider services, CancellationToken ct);
    }

    private sealed class CommandInvoker<TCommand, TResult> : Invoker<TResult> where TCommand : ICommand<TResult>
    {
        public override Task<TResult> InvokeAsync(object request, IServiceProvider services, CancellationToken ct)
        {
            var command = (TCommand)request;
            var handler = services.GetRequiredService<ICommandHandler<TCommand, TResult>>();
            return Pipeline.Run(command, services, () => handler.HandleAsync(command, ct), ct);
        }
    }

    private sealed class QueryInvoker<TQuery, TResult> : Invoker<TResult> where TQuery : IQuery<TResult>
    {
        public override Task<TResult> InvokeAsync(object request, IServiceProvider services, CancellationToken ct)
        {
            var query = (TQuery)request;
            var handler = services.GetRequiredService<IQueryHandler<TQuery, TResult>>();
            return Pipeline.Run(query, services, () => handler.HandleAsync(query, ct), ct);
        }
    }
}
