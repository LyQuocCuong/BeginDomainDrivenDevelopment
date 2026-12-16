using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Tests.SharedKernel;

public class MoneyTests
{
    [Fact]
    public void Two_amounts_of_the_same_value_and_currency_are_equal()
    {
        Money.Vnd(100_000m).ShouldBe(Money.Vnd(100_000m));
        (Money.Vnd(100_000m) == Money.Vnd(100_000m)).ShouldBeTrue();
        Money.Vnd(100_000m).GetHashCode().ShouldBe(Money.Vnd(100_000m).GetHashCode());
    }

    [Fact]
    public void The_same_amount_in_different_currencies_is_not_equal() =>
        new Money(10m, Currency.Usd).ShouldNotBe(new Money(10m, Currency.Vnd));

    [Fact]
    public void Money_cannot_be_negative() =>
        Should.Throw<DomainException>(() => Money.Vnd(-1m));

    [Fact]
    public void Dong_has_no_minor_unit_so_amounts_are_rounded_on_creation() =>
        Money.Vnd(10_000.6m).ShouldBe(Money.Vnd(10_001m));

    [Fact]
    public void Dollars_keep_two_decimals() =>
        new Money(19.999m, Currency.Usd).Amount.ShouldBe(20.00m);

    [Fact]
    public void Adding_money_returns_a_new_value_and_leaves_the_operands_untouched()
    {
        var price = Money.Vnd(100_000m);
        var shipping = Money.Vnd(30_000m);

        var total = price + shipping;

        total.ShouldBe(Money.Vnd(130_000m));
        price.ShouldBe(Money.Vnd(100_000m));
    }

    [Fact]
    public void Money_in_different_currencies_cannot_be_added() =>
        Should.Throw<DomainException>(() => Money.Vnd(1m) + new Money(1m, Currency.Usd));

    [Fact]
    public void Subtracting_more_than_you_have_is_rejected() =>
        Should.Throw<DomainException>(() => Money.Vnd(10m) - Money.Vnd(20m));

    [Fact]
    public void Multiplying_by_a_quantity_gives_a_line_total() =>
        (Money.Vnd(25_000_000m) * 2).ShouldBe(Money.Vnd(50_000_000m));

    [Fact]
    public void Money_can_be_compared() =>
        (Money.Vnd(2m) > Money.Vnd(1m)).ShouldBeTrue();

    [Theory]
    [InlineData("vnd")]
    [InlineData(" VND ")]
    public void A_currency_code_is_case_insensitive(string code) =>
        Currency.FromCode(code).ShouldBe(Currency.Vnd);

    [Fact]
    public void An_unsupported_currency_is_rejected() =>
        Should.Throw<DomainException>(() => Currency.FromCode("BTC"));
}
