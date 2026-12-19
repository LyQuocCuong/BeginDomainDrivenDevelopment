using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Tests.Customers;

public class CustomerTests
{
    private static readonly CustomerId LinhId = new(Guid.Parse("0193f0aa-0000-7000-8000-000000000001"));

    private static Customer Linh() => Customer.Reconstitute(LinhId, "Tran Linh", new Email("linh@example.com"));

    [Fact]
    public void A_customer_who_changes_name_and_email_is_still_the_same_customer()
    {
        var before = Linh();
        var after = Linh();

        after.Rename("Tran Thi Linh");
        after.ChangeEmail(new Email("linh.tran@example.com"));

        after.ShouldBe(before);
    }

    [Fact]
    public void Two_customers_with_identical_details_but_different_ids_are_different_people()
    {
        var one = Customer.Register("Nguyen An", new Email("an@example.com"));
        var other = Customer.Register("Nguyen An", new Email("an@example.com"));

        one.ShouldNotBe(other);
        (one == other).ShouldBeFalse();
    }

    [Fact]
    public void The_same_customer_loaded_twice_counts_once_in_a_set()
    {
        var loadedByCheckout = Linh();
        var loadedByLoyalty = Linh();

        var customers = new HashSet<Customer> { loadedByCheckout, loadedByLoyalty };

        customers.Count.ShouldBe(1);
        ReferenceEquals(loadedByCheckout, loadedByLoyalty).ShouldBeFalse();
    }

    [Fact]
    public void The_hash_code_does_not_change_when_attributes_change()
    {
        var linh = Linh();
        var hash = linh.GetHashCode();

        linh.Rename("Linh T.");

        linh.GetHashCode().ShouldBe(hash);
    }

    [Fact]
    public void An_entity_cannot_be_created_without_an_identity() =>
        Should.Throw<DomainException>(() => Customer.Reconstitute(default, "Nguyen An", new Email("an@example.com")));

    [Fact]
    public void A_customer_needs_a_name() =>
        Should.Throw<DomainException>(() => Customer.Register(" ", new Email("an@example.com")));
}
