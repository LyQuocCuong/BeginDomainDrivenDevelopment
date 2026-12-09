using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopFlow.Legacy.Data;
using ShopFlow.Legacy.Models;
using ShopFlow.Legacy.Services;

namespace ShopFlow.Legacy.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController(ShopDbContext db, OrderService orderService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateOrderRequest req)
    {
        if (req.Items.Count == 0) return BadRequest("Order must have items");

        var order = await orderService.CreateOrderAsync(req);
        return CreatedAtAction(nameof(Get), new { id = order.Id }, order);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var order = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
        return order is null ? NotFound() : Ok(order);
    }

    [HttpPut("{id:int}/address")]
    public async Task<IActionResult> ChangeAddress(int id, ChangeAddressRequest req)
    {
        var order = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();

        order.ShippingAddress = req.ShippingAddress;

        // Address may change the shipping fee one day, so "recalculate" the total here.
        order.Total = order.Items.Sum(i => i.UnitPrice * i.Quantity) + order.ShippingFee;

        await db.SaveChangesAsync();
        return Ok(order);
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        var order = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();

        order.Status = "Canceled";
        foreach (var item in order.Items)
        {
            var product = await db.Products.FindAsync(item.ProductId);
            if (product != null) product.Stock += item.Quantity;
        }

        await db.SaveChangesAsync();
        return Ok(order);
    }
}
