using System.Globalization;
using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.SharedKernel;

/// <summary>
/// An amount in a currency. Immutable, validated, compared by value (a `record` gives you Equals/GetHashCode/==).
/// </summary>
public sealed record Money : IComparable<Money>
{
    public Money(decimal amount, Currency currency)
    {
        // TODO Lab 06:
        //  - currency is required (ArgumentNullException.ThrowIfNull)
        //  - round to currency.DecimalPlaces with MidpointRounding.AwayFromZero (VND has no decimals)
        //  - a negative amount is a DomainException
        //  - assign Amount and Currency
        throw new NotImplementedException("TODO Lab 06");
    }

    // Get-only on purpose: with `init`, `money with { Amount = -5 }` would skip the validation above.
    public decimal Amount { get; }
    public Currency Currency { get; }

    public static Money Vnd(decimal amount) => new(amount, Currency.Vnd);

    public static Money Zero(Currency currency) => new(0, currency);

    // TODO Lab 06: same currency only (EnsureSameCurrency), return a NEW Money.
    public Money Add(Money other) => throw new NotImplementedException("TODO Lab 06");

    // TODO Lab 06: same currency only; subtracting more than you have is a DomainException.
    public Money Subtract(Money other) => throw new NotImplementedException("TODO Lab 06");

    // TODO Lab 06: a negative factor is a DomainException.
    public Money Multiply(decimal factor) => throw new NotImplementedException("TODO Lab 06");

    // TODO Lab 06: same currency only, then compare Amount.
    public int CompareTo(Money? other) => throw new NotImplementedException("TODO Lab 06");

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
