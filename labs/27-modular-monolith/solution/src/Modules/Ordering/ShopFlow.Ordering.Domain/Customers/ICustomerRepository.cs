namespace ShopFlow.Ordering.Domain.Customers;

public interface ICustomerRepository
{
    Task<Customer?> GetAsync(CustomerId id, CancellationToken ct = default);
    Task AddAsync(Customer customer, CancellationToken ct = default);
}
