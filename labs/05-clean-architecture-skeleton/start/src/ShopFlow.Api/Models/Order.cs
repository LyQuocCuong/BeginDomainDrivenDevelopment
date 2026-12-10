using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShopFlow.Api.Models;

// The "domain model" is shaped by the database (attributes, public setters) and the rules live in Program.cs.
[Table("orders")]
public class Order
{
    [Key] public Guid Id { get; set; }
    [MaxLength(200)] public string CustomerEmail { get; set; } = "";
    public string Status { get; set; } = "Draft";
    public decimal TotalAmount { get; set; }
    public List<OrderLine> Lines { get; set; } = new();
}

[Table("order_lines")]
public class OrderLine
{
    [Key] public int Id { get; set; }
    public Guid OrderId { get; set; }
    [MaxLength(50)] public string Sku { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
