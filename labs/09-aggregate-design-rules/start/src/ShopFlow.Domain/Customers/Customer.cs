using ShopFlow.Domain.Carts;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Customers;

/// <summary>
/// The prototype's "god aggregate": the customer owns her cart AND every order she ever placed, because
/// "an order belongs to a customer" and "it is convenient to have everything in one place".
///
/// What it costs (ticket SF-1105):
///   - renaming a customer loads (and change-tracks) her whole order history;
///   - adding to the cart and paying an order on two devices touch the SAME aggregate → concurrency conflicts;
///   - the rule "at most 3 unpaid orders" is the only reason Orders is in here.
///
/// TODO Lab 09: split it.
///   - Customer keeps only her own data (Name, Email) — remove _orders, Orders, Cart, StartOrder.
///   - Cart and Order are their own aggregates and know the customer by CustomerId (they already do).
///   - The "3 unpaid orders" rule does not justify a huge boundary; Lab 10 moves it to a domain service.
/// </summary>
public sealed class Customer : Entity<CustomerId>
{
    public const int MaxUnpaidOrders = 3;

    private readonly List<Order> _orders = [];

    public Customer(CustomerId id, string name, Email email) : base(id)
    {
        Name = RequireName(name);
        Email = email;
        Cart = Cart.StartFor(id);
    }

    public string Name { get; private set; }
    public Email Email { get; private set; }
    public Cart Cart { get; }
    public IReadOnlyCollection<Order> Orders => _orders.AsReadOnly();

    public static Customer Register(string name, Email email) => new(CustomerId.New(), name, email);

    public void Rename(string name) => Name = RequireName(name);

    public void ChangeEmail(Email email) => Email = email;

    public Order StartOrder()
    {
        if (_orders.Count(o => o.Status == OrderStatus.AwaitingPayment) >= MaxUnpaidOrders)
            throw new DomainException($"A customer can have at most {MaxUnpaidOrders} unpaid orders.");

        var order = Order.StartCheckout(Id, Email);
        _orders.Add(order);
        return order;
    }

    private static string RequireName(string name) =>
        string.IsNullOrWhiteSpace(name) ? throw new DomainException("A customer needs a name.") : name.Trim();
}
