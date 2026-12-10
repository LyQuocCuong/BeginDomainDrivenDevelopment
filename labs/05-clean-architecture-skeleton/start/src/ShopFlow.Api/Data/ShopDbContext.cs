using Microsoft.EntityFrameworkCore;
using ShopFlow.Api.Models;

namespace ShopFlow.Api.Data;

public class ShopDbContext(DbContextOptions<ShopDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Order>().Property(o => o.TotalAmount).HasConversion<double>();
        b.Entity<OrderLine>().Property(l => l.UnitPrice).HasConversion<double>();
    }
}
