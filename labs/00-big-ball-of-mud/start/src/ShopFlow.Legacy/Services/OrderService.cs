using Microsoft.EntityFrameworkCore;
using ShopFlow.Legacy.Data;
using ShopFlow.Legacy.Models;

namespace ShopFlow.Legacy.Services;

// A classic "Transaction Script": one procedure per use case, the Order object is just data.
public class OrderService(ShopDbContext db)
{
    public const decimal StandardShippingFee = 30_000m;

    public async Task<Order> CreateOrderAsync(CreateOrderRequest req)
    {
        var order = new Order
        {
            CustomerEmail = req.CustomerEmail,
            ShippingAddress = req.ShippingAddress,
            CouponCode = req.CouponCode,
            Status = "New",
            CreatedAt = DateTime.UtcNow,
        };

        foreach (var line in req.Items)
        {
            var product = await db.Products.FindAsync(line.ProductId)
                          ?? throw new Exception("Product not found");

            // "The controller already checks stock" — said someone, once.
            product.Stock -= line.Quantity;

            order.Items.Add(new OrderItem
            {
                ProductId = product.Id,
                Quantity = line.Quantity,
                UnitPrice = product.Price,
            });
        }

        // Free shipping from 3 items.
        order.ShippingFee = order.Items.Sum(i => i.Quantity) >= 3 ? 0 : StandardShippingFee;

        var subtotal = order.Items.Sum(i => i.UnitPrice * i.Quantity);
        order.Total = subtotal + order.ShippingFee;

        if (!string.IsNullOrWhiteSpace(req.CouponCode))
        {
            var coupon = await db.Coupons.FirstOrDefaultAsync(c => c.Code == req.CouponCode && c.IsActive);
            if (coupon != null)
            {
                order.Total = order.Total - order.Total * coupon.Percent / 100;
            }
        }

        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return order;
    }
}
