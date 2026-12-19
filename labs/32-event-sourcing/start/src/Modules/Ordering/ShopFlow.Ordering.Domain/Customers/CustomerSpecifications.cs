using System.Linq.Expressions;
using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.Ordering.Domain.Customers;

// Lab 23 — specifications about a CUSTOMER. Each one is a small, named rule of the Ubiquitous Language.
// They only use what EF Core can translate (a column compared with a value), because Marketing runs them against the
// whole customer table (ICustomerRepository.CountAsync), not only against one customer in memory.

/// <summary>Exactly this tier. Translates to <c>"Tier" = 'Gold'</c> (the converter of Lab 22 stores the name).</summary>
public sealed class HasTier(MembershipTier tier) : Specification<Customer>
{
    public override Expression<Func<Customer, bool>> ToExpression() => customer => customer.Tier == tier;
    public override string Description => $"tier {tier.Name}";
}

/// <summary>
/// "VIP member" in ShopFlow's language = Gold or above. Built as a COMPOSITE of <see cref="HasTier"/> leaves —
/// <c>Gold OR Platinum</c> today; a new tier above Gold joins automatically.
/// Why not <c>customer =&gt; customer.Tier &gt;= MembershipTier.Gold</c>? It is correct IN MEMORY (the smart enum compares
/// by Value), but the column stores the NAME: EF Core writes <c>WHERE "Tier" &gt;= 'Gold'</c> and PostgreSQL compares
/// text alphabetically — Regular and Silver come after Gold. No exception, just the wrong customers (README, Break &amp; Fix).
/// Equality is safe to translate; ordering of a converted value is not.
/// </summary>
public sealed class IsVipMember : Specification<Customer>
{
    public static readonly MembershipTier LowestVipTier = MembershipTier.Gold;

    public override Expression<Func<Customer, bool>> ToExpression() =>
        MembershipTier.All
            .Where(tier => tier >= LowestVipTier)
            .Select(Specification<Customer> (tier) => new HasTier(tier))
            .Aggregate((vip, next) => vip.Or(next))
            .ToExpression();

    public override string Description => "VIP member";
}

/// <summary>"First-time buyer" = none of her orders has been paid yet.</summary>
public sealed class IsFirstTimeBuyer : Specification<Customer>
{
    public override Expression<Func<Customer, bool>> ToExpression() => customer => customer.PaidOrders == 0;
    public override string Description => "first-time buyer";
}
