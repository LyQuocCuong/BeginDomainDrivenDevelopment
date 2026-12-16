using System.Globalization;
using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.SharedKernel;

/// <summary>
/// An amount in a currency. Immutable, validated, compared by value.
/// Rounds to the currency's minor unit on creation (VND has no decimals) so totals never drift by "a few dong",
/// and refuses to mix currencies.
/// </summary>
public sealed record Money : IComparable<Money>
{
    public Money(decimal amount, Currency currency)
    {
        ArgumentNullException.ThrowIfNull(currency);
        var rounded = Math.Round(amount, currency.DecimalPlaces, MidpointRounding.AwayFromZero);
        if (rounded < 0)
            throw new DomainException("Money cannot be negative.");

        Amount = rounded;
        Currency = currency;
    }

    // Get-only properties: a `with` expression cannot bypass the validation above.
    public decimal Amount { get; }
    public Currency Currency { get; }

    public static Money Vnd(decimal amount) => new(amount, Currency.Vnd);

    public static Money Zero(Currency currency) => new(0, currency);

    public Money Add(Money other)
    {
        EnsureSameCurrency(other);
        return new Money(Amount + other.Amount, Currency);
    }

    public Money Subtract(Money other)
    {
        EnsureSameCurrency(other);
        if (other.Amount > Amount)
            throw new DomainException($"Cannot subtract {other} from {this}.");
        return new Money(Amount - other.Amount, Currency);
    }

    public Money Multiply(decimal factor)
    {
        if (factor < 0) throw new DomainException("Money cannot be multiplied by a negative factor.");
        return new Money(Amount * factor, Currency);
    }

    public int CompareTo(Money? other)
    {
        ArgumentNullException.ThrowIfNull(other);
        EnsureSameCurrency(other);
        return Amount.CompareTo(other.Amount);
    }

    public static Money operator +(Money left, Money right) => left.Add(right);
    public static Money operator -(Money left, Money right) => left.Subtract(right);
    public static Money operator *(Money money, decimal factor) => money.Multiply(factor);
    public static bool operator >(Money left, Money right) => left.CompareTo(right) > 0;
    public static bool operator <(Money left, Money right) => left.CompareTo(right) < 0;
    public static bool operator >=(Money left, Money right) => left.CompareTo(right) >= 0;
    public static bool operator <=(Money left, Money right) => left.CompareTo(right) <= 0;

    public override string ToString() =>
        $"{Amount.ToString("N" + Currency.DecimalPlaces, CultureInfo.InvariantCulture)} {Currency.Code}";

    private void EnsureSameCurrency(Money other)
    {
        if (other.Currency != Currency)
            throw new DomainException($"Cannot combine {Currency} with {other.Currency}.");
    }
}
