using Microsoft.EntityFrameworkCore;
using ShopFlow.Api.Data;
using ShopFlow.Api.Models;

// TODO Lab 05: business rules (at least one line, total, "only AwaitingPayment can be paid", amount must match)
// are written inside HTTP handlers, next to EF Core queries. Testing a rule means starting a web server and a database.
// Move them to a pure Domain layer (Order), orchestrate in Application (use-case handlers), keep EF Core in
// Infrastructure, and make this file a thin composition root. ArchitectureTests must turn green.

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<ShopDbContext>(o => o.UseSqlite("Data Source=shopflow.db"));
var app = builder.Build();

using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<ShopDbContext>().Database.EnsureCreated();

app.MapPost("/orders", async (Order input, ShopDbContext db) =>
{
    if (input.Lines.Count == 0) return Results.BadRequest(new { error = "Order needs lines" });

    input.Id = Guid.NewGuid();
    input.Status = "AwaitingPayment";
    input.TotalAmount = input.Lines.Sum(l => l.Quantity * l.UnitPrice);
    db.Orders.Add(input);
    await db.SaveChangesAsync();
    return Results.Created($"/orders/{input.Id}", new { input.Id });
});

app.MapGet("/orders/{id:guid}", async (Guid id, ShopDbContext db) =>
    await db.Orders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.Id == id) is { } order
        ? Results.Ok(order)
        : Results.NotFound());

app.MapPost("/orders/{id:guid}/payments", async (Guid id, PaymentRequest body, ShopDbContext db) =>
{
    var order = await db.Orders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.Id == id);
    if (order is null) return Results.NotFound();
    if (order.Status != "AwaitingPayment") return Results.BadRequest(new { error = "Not awaiting payment" });

    // Same total formula as above... for now.
    var total = order.Lines.Sum(l => l.Quantity * l.UnitPrice);
    if (body.AmountReceived != total) return Results.BadRequest(new { error = "Amount mismatch" });

    order.Status = "Paid";
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.Run();

public record PaymentRequest(decimal AmountReceived);

public partial class Program;
