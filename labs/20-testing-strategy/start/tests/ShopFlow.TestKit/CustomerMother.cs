using ShopFlow.Domain.Customers;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.TestKit;

/// <summary>
/// Object Mother: a few well-known customers that tests share by NAME. "Linh, a Gold customer" says more than three
/// lines of Customer.Register(…). Keep it small — every test that relies on Linh's exact data is coupled to this file
/// (Fowler's warning); for data a test really cares about, vary it with a parameter or use a builder.
/// </summary>
public static class CustomerMother
{
    /// <summary>The everyday customer of the unit tests (no database: the email may repeat).</summary>
    public static Customer Linh(CustomerTier tier = CustomerTier.Regular) =>
        Customer.Register("Tran Linh", new Email("linh@example.com"), tier);

    public static Customer An() => Customer.Register("Nguyen An", new Email("an@example.com"));

    /// <summary>For tests against a REAL database, where Email has a unique index and the database is shared.</summary>
    public static Customer Unique(string name = "Test Customer", CustomerTier tier = CustomerTier.Regular) =>
        Customer.Register(name, UniqueEmail(), tier);

    public static Email UniqueEmail() => new($"customer.{Guid.NewGuid():N}@example.com");
}
