using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopFlow.Legacy.Data;
using ShopFlow.Legacy.Models;

namespace ShopFlow.Legacy.Controllers;

// Added in a rush for the marketplace launch: copy-paste of OrderService, "we'll refactor later".
[ApiController]
[Route("api/import")]
public class ImportController(ShopDbContext db) : ControllerBase
{
    [HttpPost("marketplace-orders")]
    public async Task<IActionResult> ImportMarketplaceOrders(List<MarketplaceOrder> orders)
    {
        var created = new List<int>();
        foreach (var mo in orders)
        {
            var product = await db.Products.FirstOrDefaultAsync(p => p.Sku == mo.Sku);
            if (product is null) continue;

            product.Stock -= mo.Qty;

            var order = new Order
            {
                CustomerEmail = mo.BuyerEmail,
                ShippingAddress = mo.Address,
                Status = "New",
                Source = "Marketplace",
                CreatedAt = DateTime.UtcNow,
                ShippingFee = 0, // the marketplace charges shipping itself
                Items = { new OrderItem { ProductId = product.Id, Quantity = mo.Qty, UnitPrice = product.Price } },
            };
            order.Total = product.Price * mo.Qty;
            db.Orders.Add(order);
            await db.SaveChangesAsync();
            created.Add(order.Id);
        }

        return Ok(created);
    }
}
