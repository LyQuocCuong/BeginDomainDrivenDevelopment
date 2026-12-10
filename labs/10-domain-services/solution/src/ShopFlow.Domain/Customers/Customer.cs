using ShopFlow.Domain.Common;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Customers;

/// <summary>
/// A customer is an entity: she can change her name and her e-mail and is still the same customer.
/// (Lab 09 makes Customer its own aggregate, referenced from Order by CustomerId.)
/// </summary>
public sealed class Customer : Entity<CustomerId>
{
    // Public so that persistence and tests can rebuild an existing customer; Lab 11 discusses factories vs constructors.
    public Customer(CustomerId id, string name, Email email, CustomerTier tier = CustomerTier.Regular) : base(id)
    {
        Name = RequireName(name);
        Email = email;
        Tier = tier;
    }

    public string Name { get; private set; }
    public Email Email { get; private set; }
    public CustomerTier Tier { get; private set; }

    public static Customer Register(string name, Email email, CustomerTier tier = CustomerTier.Regular) =>
        new(CustomerId.New(), name, email, tier);

    public void Rename(string name) => Name = RequireName(name);

    public void ChangeEmail(Email email) => Email = email;

    public void MoveToTier(CustomerTier tier) => Tier = tier;

    private static string RequireName(string name) =>
        string.IsNullOrWhiteSpace(name) ? throw new DomainException("A customer needs a name.") : name.Trim();
}
