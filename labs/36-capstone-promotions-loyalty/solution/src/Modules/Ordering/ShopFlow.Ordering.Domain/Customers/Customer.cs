using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Customers;

/// <summary>
/// Lab 11: two factories, no public constructor —
///   <see cref="Register"/> creates a NEW customer (new id, today's rules apply),
///   <see cref="Reconstitute"/> rebuilds an EXISTING one from storage (keeps its id; EF Core in Lab 16 can use the
///   private constructor directly).
/// A customer is an entity: she can change her name and her e-mail and is still the same customer.
/// (Lab 09 makes Customer its own aggregate, referenced from Order by CustomerId.)
/// </summary>
public sealed class Customer : AggregateRoot<CustomerId>
{
    private Customer(CustomerId id, string name, Email email, MembershipTier? tier = null) : base(id)
    {
        Name = RequireName(name);
        Email = email;
        Tier = tier ?? MembershipTier.Regular;
    }

    public string Name { get; private set; }
    public Email Email { get; private set; }
    /// <summary>
    /// Lab 36: a COPY. The Loyalty context decides the tier (it counts the points) and tells Ordering through
    /// MembershipTierChanged; Ordering keeps the tier only because pricing needs it at checkout, in the same transaction.
    /// </summary>
    public MembershipTier Tier { get; private set; }

    /// <summary>Lab 23: how many of her orders were paid. 0 = a first-time buyer (see <see cref="IsFirstTimeBuyer"/>).</summary>
    public int PaidOrders { get; private set; }

    public static Customer Reconstitute(CustomerId id, string name, Email email, MembershipTier? tier = null) =>
        new(id, name, email, tier);

    /// <summary>A NEW customer: raises CustomerRegistered. Reconstitute does not — she was registered long ago.</summary>
    public static Customer Register(string name, Email email, MembershipTier? tier = null)
    {
        var customer = new Customer(CustomerId.New(), name, email, tier);
        customer.Raise(new CustomerRegistered(customer.Id, email));
        return customer;
    }

    public void Rename(string name) => Name = RequireName(name);

    public void ChangeEmail(Email email) => Email = email;

    public void MoveToTier(MembershipTier tier) => Tier = tier;

    /// <summary>
    /// One of her orders was paid: count it (Lab 23 — "first-time buyer" is a pricing rule, so the count stays here).
    /// Lab 36: the loyalty POINTS left this aggregate for the Loyalty context — Customer had become the place where every
    /// team put "its" customer data (a god aggregate): pricing, profile, points, and soon vouchers and expiry dates.
    /// </summary>
    public void RecordPaidOrder() => PaidOrders++;

    private static string RequireName(string name) =>
        string.IsNullOrWhiteSpace(name) ? throw new DomainException("A customer needs a name.") : name.Trim();
}
