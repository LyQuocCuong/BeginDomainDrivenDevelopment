using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Carts;

/// <summary>
/// The cart is its OWN aggregate (Lab 09): it changes many times a minute while the customer browses, so it must not
/// share a boundary — or a version number — with the customer's profile or her orders.
/// It knows its owner by <see cref="CustomerId"/> only.
/// </summary>
public sealed class Cart : AggregateRoot<CartId>
{
    public const int MaxItems = 50;

    private readonly List<CartItem> _items = [];

    private Cart(CartId id, CustomerId customerId) : base(id) => CustomerId = customerId;

    public CustomerId CustomerId { get; }
    public IReadOnlyCollection<CartItem> Items => _items.AsReadOnly();
    public bool IsEmpty => _items.Count == 0;

    public static Cart StartFor(CustomerId customerId) => new(CartId.New(), customerId);

    public Result AddItem(Sku sku, Quantity quantity)
    {
        var index = _items.FindIndex(i => i.Sku == sku);
        if (index >= 0)
        {
            _items[index] = _items[index].Increase(quantity);
            return Result.Success();
        }

        if (_items.Count >= MaxItems) throw new DomainException(CartErrors.Full.Message); // TODO Lab 13: return the error instead of throwing
        _items.Add(new CartItem(sku, quantity));
        return Result.Success();
    }

    public Result RemoveItem(Sku sku)
    {
        var index = _items.FindIndex(i => i.Sku == sku);
        if (index < 0) throw new DomainException(CartErrors.ItemNotFound(sku).Message); // TODO Lab 13: return the error instead of throwing

        _items.RemoveAt(index);
        return Result.Success();
    }

    public void Clear() => _items.Clear();

    /// <summary>
    /// FACTORY METHOD on an aggregate that creates ANOTHER aggregate: the cart knows what was chosen, the price list
    /// knows today's prices, and the Order — built only through its own public methods — enforces its own invariants
    /// (e.g. max 20 lines even though a cart can hold 50 products).
    /// The cart is NOT emptied here: that would change two aggregates in one transaction (Lab 09). Lab 12 empties it
    /// when the OrderPlaced event arrives.
    /// </summary>
    public Result<Order> Checkout(Email customerEmail, PriceList prices)
    {
        if (IsEmpty) throw new DomainException(CartErrors.Empty.Message); // TODO Lab 13: return the error instead of throwing

        var order = Order.StartCheckout(CustomerId, customerEmail);
        foreach (var item in _items)
        {
            var price = prices.PriceOf(item.Sku);
            if (price.IsFailure) return price.Error;

            var added = order.AddLine(item.Sku, item.Quantity, price.Value);
            if (added.IsFailure) return added.Error;   // the Order's own invariants decide (max 20 lines)
        }

        return order;
    }
}
