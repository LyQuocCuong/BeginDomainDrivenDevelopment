using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Carts;

/// <summary>
/// The cart is its OWN aggregate (Lab 09): it changes many times a minute while the customer browses, so it must not
/// share a boundary — or a version number — with the customer's profile or her orders.
/// It knows its owner by <see cref="CustomerId"/> only.
/// </summary>
public sealed class Cart : Entity<CartId>
{
    public const int MaxItems = 50;

    private readonly List<CartItem> _items = [];

    private Cart(CartId id, CustomerId customerId) : base(id) => CustomerId = customerId;

    public CustomerId CustomerId { get; }
    public IReadOnlyCollection<CartItem> Items => _items.AsReadOnly();
    public bool IsEmpty => _items.Count == 0;

    public static Cart StartFor(CustomerId customerId) => new(CartId.New(), customerId);

    public void AddItem(Sku sku, Quantity quantity)
    {
        var index = _items.FindIndex(i => i.Sku == sku);
        if (index >= 0)
        {
            _items[index] = _items[index].Increase(quantity);
            return;
        }

        if (_items.Count >= MaxItems)
            throw new DomainException($"A cart can hold at most {MaxItems} different products.");
        _items.Add(new CartItem(sku, quantity));
    }

    public void RemoveItem(Sku sku)
    {
        var index = _items.FindIndex(i => i.Sku == sku);
        if (index < 0)
            throw new DomainException($"The cart has no {sku}.");
        _items.RemoveAt(index);
    }

    public void Clear() => _items.Clear();
}
