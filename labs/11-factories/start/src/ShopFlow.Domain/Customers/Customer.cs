using ShopFlow.Domain.Common;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Customers;

/// <summary>
/// Lab 11: two factories, no public constructor —
///   <see cref="Register"/> creates a NEW customer (new id, today's rules apply),
///   <see cref="Reconstitute"/> rebuilds an EXISTING one from storage (keeps its id; EF Core in Lab 16 can use the
///   private constructor directly).
/// A customer is an entity: she can change her name and her e-mail and is still the same customer.
/// (Lab 09 makes Customer its own aggregate, referenced from Order by CustomerId.)
/// </summary>
public sealed class Customer : Entity<CustomerId>
{
    // TODO Lab 11: a public constructor lets anyone `new` a customer with any id. Make it private: new customers come
    //              from Register (new id), stored ones from Reconstitute (stored id).
    public Customer(CustomerId id, string name, Email email, CustomerTier tier = CustomerTier.Regular) : base(id)
    {
        Name = RequireName(name);
        Email = email;
        Tier = tier;
    }

    public string Name { get; private set; }
    public Email Email { get; private set; }
    public CustomerTier Tier { get; private set; }

    public static Customer Reconstitute(CustomerId id, string name, Email email, CustomerTier tier = CustomerTier.Regular) =>
        new(id, name, email, tier);

    public static Customer Register(string name, Email email, CustomerTier tier = CustomerTier.Regular) =>
        new(CustomerId.New(), name, email, tier);

    public void Rename(string name) => Name = RequireName(name);

    public void ChangeEmail(Email email) => Email = email;

    public void MoveToTier(CustomerTier tier) => Tier = tier;

    private static string RequireName(string name) =>
        string.IsNullOrWhiteSpace(name) ? throw new DomainException("A customer needs a name.") : name.Trim();
}
