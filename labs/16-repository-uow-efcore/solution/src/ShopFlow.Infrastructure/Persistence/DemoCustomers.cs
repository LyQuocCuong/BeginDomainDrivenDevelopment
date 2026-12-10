using ShopFlow.Domain.Customers;

namespace ShopFlow.Infrastructure.Persistence;

/// <summary>Ids used by ShopFlow.Api.http — the same in memory and in PostgreSQL (seeded by CustomerConfiguration).</summary>
public static class DemoCustomers
{
    public static readonly CustomerId Regular = new(Guid.Parse("0193f0aa-0000-7000-8000-000000000001"));
    public static readonly CustomerId Gold = new(Guid.Parse("0193f0aa-0000-7000-8000-000000000002"));
}
