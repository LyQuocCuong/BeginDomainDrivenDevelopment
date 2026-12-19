namespace ShopFlow.Legacy.Models;

// "Models" written in a hurry in 2023: data bags with public setters.
// Every rule about them lives somewhere else (controllers, services, SQL...).

public class Product
{
    public int Id { get; set; }
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public double WeightKg { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Order
{
    public int Id { get; set; }
    public string CustomerEmail { get; set; } = "";
    public string ShippingAddress { get; set; } = "";

    // "New", "Paid", "Shipped", "Canceled"... (nobody remembers the full list)
    public string Status { get; set; } = "New";

    public string? CouponCode { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal Total { get; set; }
    public string Source { get; set; } = "Web"; // "Web" or "Marketplace"
    public DateTime CreatedAt { get; set; }
    public List<OrderItem> Items { get; set; } = new();
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public class Coupon
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public decimal Percent { get; set; }
    public bool IsActive { get; set; }
}

// Request DTOs (also used as "models" in a few places...)
public record OrderLineRequest(int ProductId, int Quantity);
public record CreateOrderRequest(string CustomerEmail, string ShippingAddress, string? CouponCode, List<OrderLineRequest> Items);
public record ChangeAddressRequest(string ShippingAddress);
public record MarketplaceOrder(string ExternalId, string BuyerEmail, string Address, string Sku, int Qty);
