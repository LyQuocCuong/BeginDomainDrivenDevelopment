namespace ShopFlow.Inventory.Domain;

// Inventory's INTERNAL model. The Inventory team refactors it freely.
// SF-1005: last sprint they renamed "Quantity" to "QtyOnHand" and added "QtyReserved" -> Ordering broke in production.
public sealed class StockItem
{
    public string Sku { get; init; } = "";
    public int QtyOnHand { get; set; }
    public int QtyReserved { get; set; }
    public string Bin { get; set; } = "";
}
