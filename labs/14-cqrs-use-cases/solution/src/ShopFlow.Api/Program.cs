using ShopFlow.Api;
using ShopFlow.Application;
using ShopFlow.Application.Abstractions;
using ShopFlow.Application.Ordering;
using ShopFlow.Domain.Common;
using ShopFlow.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Composition root: the ONLY place that knows every layer and wires ports to adapters.
builder.Services.AddApplication();
builder.Services.AddInfrastructure();

var app = builder.Build();

// Lab 14: every endpoint is "HTTP in → command/query → dispatcher → HTTP out". No business logic, no repositories here.
var orders = app.MapGroup("/orders");

orders.MapPost("/", async (PlaceOrderCommand command, IDispatcher dispatcher, CancellationToken ct) =>
{
    try
    {
        var placed = await dispatcher.SendAsync(command, ct);
        return placed.IsSuccess
            ? Results.Created($"/orders/{placed.Value}", new { id = placed.Value })
            : placed.Error.ToHttpResult();
    }
    catch (DomainException ex)
    {
        // Malformed input rejected by a value object (quantity 0, bad SKU). Lab 15 validates it before the domain.
        return Results.BadRequest(new { error = ex.Message });
    }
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

public partial class Program;
