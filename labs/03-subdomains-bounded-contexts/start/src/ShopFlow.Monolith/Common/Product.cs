namespace ShopFlow.Common;

// TODO Lab 03: this "one Product to rule them all" serves Catalog, Pricing, Inventory and Shipping at the same time.
// The real class in production has ~60 properties; this is an excerpt.
// Every team adds fields here, and a change for one team breaks another (SF-1004: Shipping changed WeightKg -> the price page changed).
// Split it into one model per bounded context: Catalog.Product, Pricing.PriceListEntry, Inventory.StockItem,
// Shipping.ShippableItem. Only the SKU is shared (ShopFlow.SharedKernel.Sku). Then delete this namespace.
public class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Sku { get; set; } = "";

    // Catalog (marketing content)
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Brand { get; set; } = "";
    public string Category { get; set; } = "";
    public List<string> ImageUrls { get; set; } = new();
    public bool IsPublished { get; set; }

    // Pricing
    public decimal ListPrice { get; set; }
    public decimal? SalePrice { get; set; }
    public decimal CostPrice { get; set; }

    // Inventory
    public int OnHand { get; set; }
    public int Reserved { get; set; }
    public int ReorderPoint { get; set; }
    public string WarehouseBin { get; set; } = "";

    // Shipping
    // Originally "net weight of the item". In SF-0987 the Shipping team changed it to "packed weight, box included".
    public double WeightKg { get; set; }
    public double LengthCm { get; set; }
    public double WidthCm { get; set; }
    public double HeightCm { get; set; }
    public bool IsFragile { get; set; }
}
