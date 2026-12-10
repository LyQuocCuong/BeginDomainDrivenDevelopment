using ShopFlow.Api;
using ShopFlow.Application;
using ShopFlow.Application.Ordering;
using ShopFlow.Domain.Common;
using ShopFlow.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Composition root: the ONLY place that knows every layer and wires ports to adapters.
builder.Services.AddApplication();
builder.Services.AddInfrastructure();

var app = builder.Build();

var orders = app.MapGroup("/orders");

orders.MapPost("/", async (PlaceOrderCommand command, PlaceOrderHandler handler, CancellationToken ct) =>
{
    try
    {
        var placed = await handler.HandleAsync(command, ct);
        return placed.IsSuccess
            ? Results.Created($"/orders/{placed.Value}", new { id = placed.Value })
            : placed.Error.ToHttpResult();                         // expected refusal: 400 / 404 / 409
    }
    catch (DomainException ex)
    {
        // Malformed input rejected by a value object (quantity 0, bad SKU). Lab 15 validates it before the domain.
        return Results.BadRequest(new { error = ex.Message });
    }
});

orders.MapGet("/{id:guid}", async (Guid id, GetOrderHandler handler, CancellationToken ct) =>
    await handler.HandleAsync(id, ct) is { } order ? Results.Ok(order) : Results.NotFound());

orders.MapPost("/{id:guid}/payments", async (Guid id, ConfirmPaymentRequest body, ConfirmPaymentHandler handler,
    CancellationToken ct) =>
{
    var paid = await handler.HandleAsync(new ConfirmPaymentCommand(id, body.AmountReceived), ct);
    return paid.IsSuccess ? Results.NoContent() : paid.Error.ToHttpResult();
});

app.Run();

public sealed record ConfirmPaymentRequest(decimal AmountReceived);

public partial class Program;
