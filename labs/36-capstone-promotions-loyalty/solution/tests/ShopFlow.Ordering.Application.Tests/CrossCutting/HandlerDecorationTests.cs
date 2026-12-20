using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Catalog;
using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Infrastructure;

namespace ShopFlow.Ordering.Application.Tests.CrossCutting;

/// <summary>
/// Lab 25: the same cross-cutting idea for USE CASES — a Scrutor open-generic decorator around every command handler,
/// compared with the pipeline behaviors of Lab 15. Kept in tests: production already logs through LoggingBehavior.
/// </summary>
public class HandlerDecorationTests
{
    [Fact]
    public void One_open_generic_line_wraps_every_command_handler()
    {
        using var services = Services(out _);

        services.GetRequiredService<ICommandHandler<CancelOrderCommand, Result>>()
            .ShouldBeOfType<AuditingCommandHandler<CancelOrderCommand, Result>>();
        services.GetRequiredService<ICommandHandler<CheckoutCartCommand, Result<Guid>>>()
            .ShouldBeOfType<AuditingCommandHandler<CheckoutCartCommand, Result<Guid>>>();
    }

    [Fact]
    public async Task The_decorator_wraps_the_handler_only_so_the_pipeline_runs_outside_it()
    {
        using var services = Services(out var audit);
        var dispatcher = services.GetRequiredService<IDispatcher>();

        (await dispatcher.SendAsync(new CancelOrderCommand(Guid.Empty), TestContext.Current.CancellationToken))
            .ShouldFailWith("validation.failed");
        audit.Calls.ShouldBeEmpty();   // ValidationBehavior refused it before the decorated handler was called

        (await dispatcher.SendAsync(new CancelOrderCommand(Guid.NewGuid(), AgentId: "agent-07", Reason: "Duplicate order"), TestContext.Current.CancellationToken))
            .ShouldFailWith("order.not_found");
        audit.Calls.ShouldBe(["CancelOrderCommand"]);
    }

    private static ServiceProvider Services(out HandlerAudit audit)
    {
        audit = new HandlerAudit();
        var services = new ServiceCollection().AddOrderingApplication().AddOrderingInfrastructure().AddCatalogModule().AddInventoryModule().AddSingleton(audit);
        services.Decorate(typeof(ICommandHandler<,>), typeof(AuditingCommandHandler<,>));
        return services.BuildServiceProvider();
    }
}

public sealed class HandlerAudit
{
    public ConcurrentQueue<string> Calls { get; } = new();
}

public sealed class AuditingCommandHandler<TCommand, TResult>(ICommandHandler<TCommand, TResult> inner, HandlerAudit audit)
    : ICommandHandler<TCommand, TResult> where TCommand : ICommand<TResult>
{
    public Task<TResult> HandleAsync(TCommand command, CancellationToken ct = default)
    {
        audit.Calls.Enqueue(typeof(TCommand).Name);
        return inner.HandleAsync(command, ct);
    }
}
