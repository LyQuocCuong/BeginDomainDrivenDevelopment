using System.Collections.Concurrent;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Infrastructure.Persistence;

public sealed class InMemoryCustomerRepository : ICustomerRepository
{
    /// <summary>Demo customers so the API can be tried from ShopFlow.Api.http.</summary>
    public static readonly CustomerId DemoRegular = DemoCustomers.Regular;
    public static readonly CustomerId DemoGold = DemoCustomers.Gold;

    private readonly ConcurrentDictionary<CustomerId, Customer> _customers = new();

    public static InMemoryCustomerRepository WithDemoCustomers()
    {
        var repository = new InMemoryCustomerRepository();
        repository._customers[DemoRegular] = Customer.Reconstitute(DemoRegular, "Nguyen An", new Email("an@example.com"));
        repository._customers[DemoGold] = Customer.Reconstitute(DemoGold, "Tran Linh", new Email("linh@example.com"), MembershipTier.Gold);
        return repository;
    }

    public Task<Customer?> GetAsync(CustomerId id, CancellationToken ct = default) =>
        Task.FromResult(_customers.GetValueOrDefault(id));

    public Task AddAsync(Customer customer, CancellationToken ct = default)
    {
        _customers[customer.Id] = customer;
        return Task.CompletedTask;
    }

    /// <summary>Everything stored — read by <see cref="InMemoryUnitOfWork"/> to collect pending domain events.</summary>
    internal IEnumerable<Customer> All => _customers.Values;
}
