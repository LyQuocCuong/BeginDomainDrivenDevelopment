using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Tests.SharedKernel;

public class SimpleValueObjectTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(1000)]
    public void A_quantity_outside_1_to_999_is_rejected(int value) =>
        Should.Throw<DomainException>(() => new Quantity(value));

    [Fact]
    public void Quantities_add_up() =>
        new Quantity(2).Add(new Quantity(3)).ShouldBe(new Quantity(5));

    [Fact]
    public void A_sku_is_normalised_to_upper_case() =>
        new Sku(" ip16-128 ").ShouldBe(new Sku("IP16-128"));

    [Theory]
    [InlineData("")]
    [InlineData("AB")]
    [InlineData("IP 16")]
    [InlineData(null)]
    public void An_invalid_sku_is_rejected(string? value) =>
        Should.Throw<DomainException>(() => new Sku(value!));

    [Fact]
    public void An_email_is_normalised_to_lower_case() =>
        new Email("An@Example.COM").ShouldBe(new Email("an@example.com"));

    [Theory]
    [InlineData("an")]
    [InlineData("an@example")]
    [InlineData("an @example.com")]
    public void An_invalid_email_is_rejected(string value) =>
        Should.Throw<DomainException>(() => new Email(value));
}
