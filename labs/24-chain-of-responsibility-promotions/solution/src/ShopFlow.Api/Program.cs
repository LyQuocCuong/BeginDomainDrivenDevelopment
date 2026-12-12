using Microsoft.EntityFrameworkCore;
using ShopFlow.Api.Endpoints;
using ShopFlow.Api.Errors;
using ShopFlow.Application;
using ShopFlow.Infrastructure;
using ShopFlow.Infrastructure.Persistence.EfCore;

var builder = WebApplication.CreateBuilder(args);

// Composition root: the ONLY place that knows every layer and wires ports to adapters.
builder.Services.AddApplication();
// Lab 16: a connection string switches the repositories from in-memory to EF Core + PostgreSQL (docker compose up -d postgres).
builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("ShopFlow"));

// Lab 19: every error the API returns is RFC 9457 Problem Details — expected ones (Results), unexpected ones
// (exceptions → UnexpectedExceptionHandler) and bare status codes (404 of an unknown route → UseStatusCodePages).
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<UnexpectedExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment() && app.Services.GetService<IServiceScopeFactory>() is { } scopes)
{
    // Development only: bring the local database to the latest migration. Production runs migrations in the pipeline.
    await using var scope = scopes.CreateAsyncScope();
    if (scope.ServiceProvider.GetService<ShopFlowDbContext>() is { } db)
        await db.Database.MigrateAsync();
}

// Lab 19: versioned, thin endpoint groups. A breaking change to the contract → /api/v2, while v1 keeps working.
var v1 = app.MapGroup("/api/v1");
v1.MapOrderEndpoints();
v1.MapCustomerEndpoints();
v1.MapPromotionEndpoints();

app.Run();

/// <summary>Visible to WebApplicationFactory&lt;Program&gt; in the API tests.</summary>
public partial class Program;
