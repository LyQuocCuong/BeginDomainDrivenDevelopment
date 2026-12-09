using Microsoft.EntityFrameworkCore;
using ShopFlow.Legacy.Models;

namespace ShopFlow.Legacy.Data;

public class ShopDbContext(DbContextOptions<ShopDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Coupon> Coupons => Set<Coupon>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // SQLite cannot order/compare decimal natively; store as double for the demo.
        b.Entity<Product>().Property(p => p.Price).HasConversion<double>();
        b.Entity<Order>().Property(o => o.Total).HasConversion<double>();
        b.Entity<Order>().Property(o => o.ShippingFee).HasConversion<double>();
        b.Entity<OrderItem>().Property(i => i.UnitPrice).HasConversion<double>();
        b.Entity<Coupon>().Property(c => c.Percent).HasConversion<double>();
    }

    public static void Seed(ShopDbContext db)
    {
        if (db.Products.Any()) return;

        db.Products.AddRange(
            new Product { Sku = "IP16-128", Name = "iPhone 16 128GB", Price = 25_000_000m, Stock = 1, WeightKg = 0.4 },
            new Product { Sku = "APP-PRO2", Name = "AirPods Pro 2", Price = 5_000_000m, Stock = 10, WeightKg = 0.2 },
            new Product { Sku = "CBL-USBC", Name = "USB-C cable 1m", Price = 200_000m, Stock = 100, WeightKg = 0.05 });
        db.Coupons.Add(new Coupon { Code = "SALE10", Percent = 10, IsActive = true });
        db.SaveChanges();
    }
}
