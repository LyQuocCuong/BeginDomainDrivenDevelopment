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

// Lets the test project start the app with WebApplicationFactory<Program>.
public partial class Program;
