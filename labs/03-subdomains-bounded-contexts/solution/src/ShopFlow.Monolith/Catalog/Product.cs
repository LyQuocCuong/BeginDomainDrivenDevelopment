using ShopFlow.SharedKernel;

namespace ShopFlow.Catalog;

/// <summary>
/// Catalog's view of a product: what we SHOW and SAY about it (marketing content).
/// No price, no stock, no weight — those belong to other contexts.
/// </summary>
public sealed class Product(Sku sku, string name, string brand, string category)
{
    public Sku Sku { get; } = sku;
    public string Name { get; private set; } = name;
    public string Brand { get; } = brand;
    public string Category { get; private set; } = category;
    public string Description { get; private set; } = "";
    public bool IsPublished { get; private set; }

    public void Describe(string description) => Description = description;

    public void Publish()
    {
        if (string.IsNullOrWhiteSpace(Description))
            throw new InvalidOperationException("A product needs a description before it is published.");
        IsPublished = true;
    }

    public void Unpublish() => IsPublished = false;
}
