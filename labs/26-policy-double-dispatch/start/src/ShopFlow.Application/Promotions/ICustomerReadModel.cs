using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;

namespace ShopFlow.Application.Promotions;

/// <summary>
/// Lab 23 — read side over customers (like IOrderReadModel of Lab 17: queries never use repositories).
/// SELECTION with a specification (Evans): the caller says WHICH customers in domain terms, the adapter decides HOW
/// to find them — a SQL WHERE in EF Core, a loop in memory. No CountGoldOrFirstTimeCustomers() per screen.
/// </summary>
public interface ICustomerReadModel
{
    Task<int> CountAsync(Specification<Customer> specification, CancellationToken ct = default);
}
