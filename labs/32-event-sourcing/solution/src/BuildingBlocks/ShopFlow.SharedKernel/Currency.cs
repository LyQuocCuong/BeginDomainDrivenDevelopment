using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.SharedKernel;

/// <summary>An ISO 4217 currency that ShopFlow accepts, with its number of minor-unit digits.</summary>
public sealed record Currency
{
    public static readonly Currency Vnd = new("VND", 0);
    public static readonly Currency Usd = new("USD", 2);

    private Currency(string code, int decimalPlaces)
    {
        Code = code;
        DecimalPlaces = decimalPlaces;
    }

    public string Code { get; }
    public int DecimalPlaces { get; }

    public static Currency FromCode(string code) => code?.Trim().ToUpperInvariant() switch
    {
        "VND" => Vnd,
        "USD" => Usd,
        _ => throw new DomainException($"Currency '{code}' is not supported."),
    };

    public override string ToString() => Code;
}
