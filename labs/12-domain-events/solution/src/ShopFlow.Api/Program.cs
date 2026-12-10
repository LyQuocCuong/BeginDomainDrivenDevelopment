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
        var id = await handler.HandleAsync(command, ct);
        return Results.Created($"/orders/{id}", new { id });
    }
    catch (DomainException ex)
    {
        return Results.BadRequest(new { error = ex.Message }); // Lab 13 + 19: Result pattern + ProblemDetails
    }
});

orders.MapGet("/{id:guid}", async (Guid id, GetOrderHandler handler, CancellationToken ct) =>
    await handler.HandleAsync(id, ct) is { } order ? Results.Ok(order) : Results.NotFound());

orders.MapPost("/{id:guid}/payments", async (Guid id, ConfirmPaymentRequest body, ConfirmPaymentHandler handler,
    CancellationToken ct) =>
{
    try
    {
        return await handler.HandleAsync(new ConfirmPaymentCommand(id, body.AmountReceived), ct)
            ? Results.NoContent()
            : Results.NotFound();
    }
    catch (DomainException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.Run();

public sealed record ConfirmPaymentRequest(decimal AmountReceived);

public partial class Program;
