using ShopFlow.SharedKernel;

namespace ShopFlow.Inventory;

/// <summary>Inventory's view of a product: how many units we HOLD and how many are promised to orders.</summary>
public sealed class StockItem(Sku sku, int onHand)
{
    public Sku Sku { get; } = sku;
    public int OnHand { get; private set; } = onHand;
    public int Reserved { get; private set; }
    public int Available => OnHand - Reserved;

    public void Reserve(int quantity)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (quantity > Available)
            throw new InvalidOperationException($"Only {Available} units of {Sku} are available.");
        Reserved += quantity;
    }

    public void Release(int quantity) => Reserved = Math.Max(0, Reserved - quantity);

    public void Receive(int quantity) => OnHand += quantity;
}
