using ShopFlow.Api;
using ShopFlow.Application;
using ShopFlow.Application.Abstractions;
using ShopFlow.Application.Ordering;
using Microsoft.EntityFrameworkCore;
using ShopFlow.Infrastructure;
using ShopFlow.Infrastructure.Persistence.EfCore;

var builder = WebApplication.CreateBuilder(args);

// Composition root: the ONLY place that knows every layer and wires ports to adapters.
builder.Services.AddApplication();
// Lab 16: a connection string switches the repositories from in-memory to EF Core + PostgreSQL (docker compose up -d postgres).
builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("ShopFlow"));

var app = builder.Build();

if (app.Environment.IsDevelopment() && app.Services.GetService<IServiceScopeFactory>() is { } scopes)
{
    // Development only: bring the local database to the latest migration. Production runs migrations in the pipeline.
    await using var scope = scopes.CreateAsyncScope();
    if (scope.ServiceProvider.GetService<ShopFlowDbContext>() is { } db)
        await db.Database.MigrateAsync();
}

// Lab 14: every endpoint is "HTTP in → command/query → dispatcher → HTTP out". No business logic, no repositories here.
var orders = app.MapGroup("/orders");

orders.MapPost("/", async (PlaceOrderCommand command, IDispatcher dispatcher, CancellationToken ct) =>
{
    // Lab 15: no try/catch any more — malformed input is stopped by the ValidationBehavior and comes back as a Result.
    var placed = await dispatcher.SendAsync(command, ct);
    return placed.IsSuccess
        ? Results.Created($"/orders/{placed.Value}", new { id = placed.Value })
        : placed.Error.ToHttpResult();
});

// Lab 17: the back-office list — GET /orders?customerId=…&status=AwaitingPayment&page=1&pageSize=20
orders.MapGet("/", async (Guid? customerId, string? status, int? page, int? pageSize, IDispatcher dispatcher,
    CancellationToken ct) =>
{
    var listed = await dispatcher.QueryAsync(new ListOrdersQuery(customerId, status, page ?? 1, pageSize ?? 20), ct);
    return listed.IsSuccess ? Results.Ok(listed.Value) : listed.Error.ToHttpResult();
});

orders.MapGet("/{id:guid}", async (Guid id, IDispatcher dispatcher, CancellationToken ct) =>
    await dispatcher.QueryAsync(new GetOrderByIdQuery(id), ct) is { } order ? Results.Ok(order) : Results.NotFound());

orders.MapPost("/{id:guid}/payments", async (Guid id, ConfirmPaymentRequest body, IDispatcher dispatcher, CancellationToken ct) =>
{
    var paid = await dispatcher.SendAsync(new ConfirmPaymentCommand(id, body.AmountReceived), ct);
    return paid.IsSuccess ? Results.NoContent() : paid.Error.ToHttpResult();
});

orders.MapPost("/{id:guid}/cancel", async (Guid id, IDispatcher dispatcher, CancellationToken ct) =>
{
    var cancelled = await dispatcher.SendAsync(new CancelOrderCommand(id), ct);
    return cancelled.IsSuccess ? Results.NoContent() : cancelled.Error.ToHttpResult();
});

// Lab 18: refunds — two staff members refunding the same order at once: one wins, the other gets 409 concurrency.conflict.
orders.MapPost("/{id:guid}/refunds", async (Guid id, RefundRequest body, IDispatcher dispatcher, CancellationToken ct) =>
{
    var refunded = await dispatcher.SendAsync(new RefundOrderCommand(id, body.Amount, body.Reason), ct);
    return refunded.IsSuccess ? Results.NoContent() : refunded.Error.ToHttpResult();
});

app.MapPost("/customers/{customerId:guid}/checkout", async (Guid customerId, CheckoutRequest? body, IDispatcher dispatcher,
    CancellationToken ct) =>
{
    var placed = await dispatcher.SendAsync(new CheckoutCartCommand(customerId, body?.CouponCode), ct);
    return placed.IsSuccess
        ? Results.Created($"/orders/{placed.Value}", new { id = placed.Value })
        : placed.Error.ToHttpResult();
});

app.Run();

public sealed record ConfirmPaymentRequest(decimal AmountReceived);

public sealed record CheckoutRequest(string? CouponCode);

public sealed record RefundRequest(decimal Amount, string Reason);

public partial class Program;
