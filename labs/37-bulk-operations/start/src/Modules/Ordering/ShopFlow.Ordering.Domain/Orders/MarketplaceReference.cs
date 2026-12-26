using System.Text.RegularExpressions;
using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.Ordering.Domain.Orders;

/// <summary>
/// Lab 37: which order of which marketplace this is — "chomay" + "CM-2026-0001". The marketplace sends the same file again
/// after a timeout; this reference is how ShopFlow knows it already has the order.
/// </summary>
public sealed partial record MarketplaceReference
{
    public MarketplaceReference(string marketplace, string orderNo)
    {
        if (!IsValid(marketplace, orderNo))
            throw new DomainException($"'{marketplace}:{orderNo}' is not a valid marketplace reference.");
        Marketplace = marketplace.Trim().ToLowerInvariant();
        OrderNo = orderNo.Trim().ToUpperInvariant();
    }

    public string Marketplace { get; }
    public string OrderNo { get; }

    public static bool IsValidMarketplace(string? marketplace) => MarketplaceFormat().IsMatch(marketplace?.Trim().ToLowerInvariant() ?? "");

    public static bool IsValid(string? marketplace, string? orderNo) =>
        IsValidMarketplace(marketplace) && OrderNoFormat().IsMatch(orderNo?.Trim().ToUpperInvariant() ?? "");

    /// <summary>The stored form, "chomay:CM-2026-0001". Neither part can contain a colon.</summary>
    public override string ToString() => $"{Marketplace}:{OrderNo}";

    public static MarketplaceReference Parse(string value) =>
        value.Split(':') is [var marketplace, var orderNo]
            ? new MarketplaceReference(marketplace, orderNo)
            : throw new DomainException($"'{value}' is not a marketplace reference.");

    [GeneratedRegex("^[a-z0-9-]{2,20}$")]
    private static partial Regex MarketplaceFormat();

    [GeneratedRegex("^[A-Z0-9-]{1,40}$")]
    private static partial Regex OrderNoFormat();
}
