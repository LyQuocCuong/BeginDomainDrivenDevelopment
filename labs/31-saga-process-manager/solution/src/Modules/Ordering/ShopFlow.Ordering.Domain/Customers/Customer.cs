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
    public MembershipTier Tier { get; private set; }
    public int LoyaltyPoints { get; private set; }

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
    /// One of her orders was paid: count it (Lab 23) and earn 1 point per 10.000 đ (rounded down), times the tier's
    /// multiplier (Lab 22: Gold ×2, Platinum ×3).
    /// </summary>
    public void RecordPaidOrder(Money amountPaid)
    {
        PaidOrders++;
        LoyaltyPoints += (int)(amountPaid.Amount / 10_000m) * Tier.PointsMultiplier;
    }

    private static string RequireName(string name) =>
        string.IsNullOrWhiteSpace(name) ? throw new DomainException("A customer needs a name.") : name.Trim();
}
