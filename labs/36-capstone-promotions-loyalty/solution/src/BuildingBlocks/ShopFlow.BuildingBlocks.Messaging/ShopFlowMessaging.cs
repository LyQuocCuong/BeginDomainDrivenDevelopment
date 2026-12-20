using System.Reflection;
using JasperFx.CodeGeneration;
using JasperFx.CodeGeneration.Model;
using ShopFlow.BuildingBlocks.Application;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.ErrorHandling;
using Wolverine.Postgresql;
using Wolverine.RabbitMQ;

namespace ShopFlow.BuildingBlocks.Messaging;

/// <summary>
/// Lab 29 — where the messages of ShopFlow go.
/// <list type="bullet">
///   <item><b>PostgresConnectionString</b> → Wolverine's durable outbox and inbox in the "wolverine" schema of the SAME
///   database: the EF Core unit of work commits the order and the outgoing message in one transaction.</item>
///   <item><b>RabbitMqConnectionString</b> → modules talk through RabbitMQ (exchanges, queues, a dead-letter queue).
///   Without it, Wolverine delivers in process through local queues — the same handlers, no broker (fast tests).</item>
/// </list>
/// </summary>
public sealed record MessagingSettings(string? PostgresConnectionString = null, string? RabbitMqConnectionString = null)
{
    public bool UsesRabbitMq => RabbitMqConnectionString is not null;
    public bool IsDurable => PostgresConnectionString is not null;

    /// <summary>Wolverine's own tables (outgoing / incoming envelopes, dead letters) — next to, not inside, the modules' schemas.</summary>
    public const string WolverineSchema = "wolverine";
}

public static class ShopFlowMessaging
{
    /// <summary>What every ShopFlow host shares. Each module then adds its own routes and handlers.</summary>
    public static WolverineOptions UseShopFlowMessaging(this WolverineOptions opts, MessagingSettings settings)
    {
        // Handlers are included EXPLICITLY by each module (IncludeType): Ordering's command handlers are also called
        // "…Handler", and must never become message handlers by accident.
        opts.Discovery.DisableConventionalDiscovery();

        // The lab compiles Wolverine's generated handler code at runtime (needs WolverineFx.RuntimeCompilation). In
        // production use TypeLoadMode.Static with code generated at build time (`dotnet run -- codegen write`).
        opts.CodeGeneration.TypeLoadMode = TypeLoadMode.Dynamic;

        // Wolverine prefers to generate `new Handler(new Repository(dbContext))` inline. Our modules hide their adapters
        // (internal classes, factory registrations), so the generated code must ask the container for them instead.
        opts.ServiceLocationPolicy = ServiceLocationPolicy.AlwaysAllowed;

        // ShopFlow runs as ONE node (a modular monolith): no leader election between nodes. Balanced when it scales out.
        opts.Durability.Mode = DurabilityMode.Solo;

        if (settings.PostgresConnectionString is { } postgres)
        {
            opts.PersistMessagesWithPostgresql(postgres, MessagingSettings.WolverineSchema);
            opts.UseEntityFrameworkCoreTransactions();
            opts.Policies.UseDurableOutboxOnAllSendingEndpoints();   // sent only if the transaction commits; retried until it works
            opts.Policies.UseDurableInboxOnAllListeners();           // received messages are stored before they are handled
            opts.Policies.UseDurableLocalQueues();

            // Lab 36: ONE OrderPaid (one envelope id) now reaches TWO queues of this process — the saga's and Loyalty's.
            // By default the inbox knows a message by its id alone: whichever queue stores it first wins, and the other
            // drops it as a duplicate (Loyalty "sometimes" got no points). Id + destination: one copy per queue.
            opts.Durability.MessageIdentity = MessageIdentity.IdAndDestination;
        }

        if (settings.RabbitMqConnectionString is { } rabbit)
            opts.UseRabbitMq(new Uri(rabbit)).AutoProvision();       // declares the exchanges, queues and bindings at start-up

        // Retries. A version conflict (two orders reserving the last unit) is worth an immediate retry on fresh data;
        // anything else gets a few slower attempts. Then the message goes to the DEAD-LETTER queue — never lost, never
        // retried forever: a human looks at it ("wolverine-dead-letter-queue" with RabbitMQ, wolverine_dead_letters in PostgreSQL).
        opts.Policies.OnException<ConcurrencyConflictException>()
            .RetryWithCooldown(TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(250));
        opts.Policies.OnAnyException()
            .RetryWithCooldown(TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(1));

        return opts;
    }

    /// <summary>
    /// Every <see cref="IIntegrationEventHandler{TEvent}"/> of a module becomes a Wolverine message handler: Wolverine
    /// generates code that resolves the class (with its dependencies) in a new scope and calls HandleAsync.
    /// Lab 31: so does every <see cref="IIntegrationCommandHandler{TCommand,TReply}"/> — the reply it returns is a
    /// CASCADING message, sent by Wolverine after the handler succeeded (through the outbox when it is durable).
    /// </summary>
    public static WolverineOptions IncludeIntegrationEventHandlersFrom(this WolverineOptions opts, Assembly assembly)
    {
        foreach (var handler in IntegrationEventHandlersIn(assembly))
            opts.Discovery.IncludeType(handler);
        return opts;
    }

    private static readonly Type[] HandlerInterfaces =
        [typeof(IIntegrationEventHandler<>), typeof(IIntegrationCommandHandler<,>), typeof(IIntegrationCommandHandler<>)];

    public static IReadOnlyList<Type> IntegrationEventHandlersIn(Assembly assembly) =>
        assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false }
                        && t.GetInterfaces().Any(i => i.IsGenericType && HandlerInterfaces.Contains(i.GetGenericTypeDefinition())))
            .ToList();
}
