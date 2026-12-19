using Microsoft.EntityFrameworkCore;
using ShopFlow.Legacy.Data;
using ShopFlow.Legacy.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddDbContext<ShopDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Shop") ?? "Data Source=shopflow-legacy.db"));
builder.Services.AddScoped<OrderService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
    db.Database.EnsureCreated();
    ShopDbContext.Seed(db);
}

app.MapControllers();
app.MapGet("/", () => "ShopFlow legacy API — try GET /api/products");
app.MapGet("/api/products", (ShopDbContext db) => db.Products.ToList());

app.Run();

// Lab 34 — the ONE change made to the legacy app: a SEAM for tests. Its global `Program` and the new Bootstrapper's
// have the same name; a test project that starts both apps reaches this one through an extern alias, and this marker
// names the legacy entry point clearly (WebApplicationFactory only needs a type of the entry assembly). Nothing else
// in the legacy app is touched.
namespace ShopFlow.Legacy
{
    /// <summary>Starts the legacy app in tests: WebApplicationFactory&lt;LegacyEntryPoint&gt;.</summary>
    public sealed class LegacyEntryPoint;
}
