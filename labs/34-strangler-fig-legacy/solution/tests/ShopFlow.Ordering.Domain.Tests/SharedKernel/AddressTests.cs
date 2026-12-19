using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Tests.SharedKernel;

public class AddressTests
{
    private static Address Home(string? note = null) =>
        new("12 Nguyen Hue", "Ben Nghe", "District 1", "Ho Chi Minh City", note);

    [Fact]
    public void Two_addresses_with_the_same_parts_are_equal() =>
        Home().ShouldBe(Home());

    [Fact]
    public void The_courier_note_is_not_part_of_the_address_identity()
    {
        (Home("Call before delivery") == Home()).ShouldBeTrue();
        Home("Call before delivery").GetHashCode().ShouldBe(Home().GetHashCode());
    }

    [Fact]
    public void Comparison_ignores_letter_case() =>
        new Address("12 nguyen hue", "ben nghe", "district 1", "ho chi minh city").ShouldBe(Home());

    [Fact]
    public void A_different_street_is_a_different_address() =>
        Home().WithStreet("14 Nguyen Hue").ShouldNotBe(Home());

    [Fact]
    public void Changing_the_street_returns_a_new_address_and_leaves_the_original_untouched()
    {
        var home = Home();

        var moved = home.WithStreet("14 Nguyen Hue");

        home.Street.ShouldBe("12 Nguyen Hue");
        moved.Street.ShouldBe("14 Nguyen Hue");
    }

    [Fact]
    public void An_address_needs_a_city() =>
        Should.Throw<DomainException>(() => new Address("12 Nguyen Hue", "Ben Nghe", "District 1", " "));
}
