using Microsoft.AspNetCore.Mvc;
using ShopFlow.Legacy.Data;

namespace ShopFlow.Legacy.Controllers;

// Written by the warehouse team for their back-office screen.
[ApiController]
[Route("api/admin/orders")]
public class AdminController(ShopDbContext db) : ControllerBase
{
    [HttpPost("{id:int}/mark-paid")]
    public async Task<IActionResult> MarkPaid(int id)
    {
        var order = await db.Orders.FindAsync(id);
        if (order is null) return NotFound();
        order.Status = "Paid";
        await db.SaveChangesAsync();
        return Ok(order);
    }

    [HttpPost("{id:int}/ship")]
    public async Task<IActionResult> Ship(int id)
    {
        var order = await db.Orders.FindAsync(id);
        if (order is null) return NotFound();

        if (order.Status == "Cancelled") return BadRequest("Order was cancelled");

        order.Status = "Shipped";
        await db.SaveChangesAsync();
        return Ok(order);
    }
}
