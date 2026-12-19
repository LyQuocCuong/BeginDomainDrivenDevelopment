using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.BuildingBlocks.Application;

namespace ShopFlow.TestKit;

/// <summary>
/// Lab 29: what Wolverine does for each delivered message, without Wolverine — a new DI scope, a new handler instance,
/// HandleAsync. For testing a module's handlers on their own (no host, no broker, no generated code).
/// </summary>
public static class IntegrationEventDelivery
{
    public static async Task DeliverAsync<TEvent>(
        this IServiceProvider services, Assembly handlers, TEvent integrationEvent, CancellationToken ct = default)
        where TEvent : class
    {
        var handlerTypes = handlers.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IIntegrationEventHandler<TEvent>).IsAssignableFrom(t));

        foreach (var type in handlerTypes)
        {
            await using var scope = services.CreateAsyncScope();
            var handler = (IIntegrationEventHandler<TEvent>)ActivatorUtilities.CreateInstance(scope.ServiceProvider, type);
            await handler.HandleAsync(integrationEvent, ct);
        }
    }

    /// <summary>Lab 31: a command and its reply, the way Wolverine handles it (new scope, new handler, the reply returned).</summary>
    public static async Task<TReply> SendAsync<TCommand, TReply>(
        this IServiceProvider services, Assembly handlers, TCommand command, CancellationToken ct = default)
        where TCommand : class where TReply : class
    {
        var type = handlers.GetTypes().Single(t => t is { IsClass: true, IsAbstract: false }
                                                   && typeof(IIntegrationCommandHandler<TCommand, TReply>).IsAssignableFrom(t));
        await using var scope = services.CreateAsyncScope();
        var handler = (IIntegrationCommandHandler<TCommand, TReply>)ActivatorUtilities.CreateInstance(scope.ServiceProvider, type);
        return await handler.HandleAsync(command, ct);
    }

    /// <summary>Lab 31: a command without a reply.</summary>
    public static async Task SendAsync<TCommand>(
        this IServiceProvider services, Assembly handlers, TCommand command, CancellationToken ct = default)
        where TCommand : class
    {
        var type = handlers.GetTypes().Single(t => t is { IsClass: true, IsAbstract: false }
                                                   && typeof(IIntegrationCommandHandler<TCommand>).IsAssignableFrom(t));
        await using var scope = services.CreateAsyncScope();
        var handler = (IIntegrationCommandHandler<TCommand>)ActivatorUtilities.CreateInstance(scope.ServiceProvider, type);
        await handler.HandleAsync(command, ct);
    }
}
