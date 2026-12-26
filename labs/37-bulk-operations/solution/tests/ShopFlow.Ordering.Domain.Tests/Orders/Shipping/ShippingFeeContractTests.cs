using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders.Shipping;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Tests.Orders.Shipping;

/// <summary>
/// Lab 22 — the rate card signed off by Logistics (SF-1801), written independently of the code. Both designs must
/// give exactly these answers; the Break &amp; Fix of the README adds a carrier to the switch design and forgets one switch.
/// </summary>
public class ShippingFeeContractTests
{
    //                 carrier,    zone,      tier,       subtotal,   fee (or refusal code), days
    public static TheoryData<string, string, string, decimal, string, int> RateCard() => new()
    {
        { "ecopost",  "Urban",    "Regular",  300_000m, "30000", 3 },
        { "ecopost",  "Suburban", "Regular",  300_000m, "30000", 4 },
        { "ecopost",  "Remote",   "Regular",  300_000m, "45000", 6 },
        { "ecopost",  "Remote",   "Gold",     500_000m, "0",     6 },
        { "ecopost",  "Urban",    "Platinum", 100_000m, "0",     3 },
        { "fastlane", "Urban",    "Regular",  300_000m, "50000", 1 },
        { "fastlane", "Suburban", "Silver",   300_000m, "60000", 2 },
        { "fastlane", "Remote",   "Regular",  900_000m, "90000", 3 },
        { "fastlane", "Remote",   "Gold",     300_000m, "45000", 3 },
        { "fastlane", "Urban",    "Platinum", 300_000m, "25000", 1 },
        { "citynow",  "Urban",    "Regular",  300_000m, "70000", 0 },
        { "citynow",  "Suburban", "Gold",     300_000m, "shipping.zone_not_served", 0 },
        { "citynow",  "Remote",   "Regular",  300_000m, "shipping.zone_not_served", 0 },
        { "pigeon",   "Urban",    "Regular",  300_000m, "shipping.unknown_carrier", 0 },
    };

    public static TheoryData<string> Designs() => ["switch", "strategy"];

    private static IShippingCalculator Design(string name) => name switch
    {
        "switch" => new SwitchShipping(),
        "strategy" => new StrategyShipping(),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    [Theory]
    [MemberData(nameof(Designs))]
    public void Every_design_follows_the_signed_off_rate_card(string design)
    {
        var calculator = Design(design);
        var mismatches = new List<string>();

        foreach (var row in RateCard())
        {
            var (carrier, zone, tier, subtotal, expected, days) = (row.Data.Item1, row.Data.Item2, row.Data.Item3, row.Data.Item4, row.Data.Item5, row.Data.Item6);
            var request = new ShippingRequest(Money.Vnd(subtotal), Enum.Parse<ShippingZone>(zone), MembershipTier.FromName(tier));
            var quote = calculator.Quote(carrier, request);

            var actual = quote.IsFailure ? quote.Error.Code : $"{quote.Value.Fee.Amount:0}";
            var actualDays = quote.IsFailure ? 0 : quote.Value.DeliveryDays;
            if (actual != expected || actualDays != days)
                mismatches.Add($"{carrier} {zone} {tier} {subtotal:0}: expected {expected}/{days}d, got {actual}/{actualDays}d");
        }

        mismatches.ShouldBeEmpty($"{design}:\n  " + string.Join("\n  ", mismatches));
    }

    [Fact]
    public void Every_carrier_has_its_own_code() =>
        StrategyShipping.All.Select(s => s.Carrier).ShouldBeUnique();

    [Fact]
    public void The_rate_card_covers_every_carrier_of_the_domain() =>
        StrategyShipping.All.Select(s => s.Carrier).ShouldBeSubsetOf(RateCard().Select(r => r.Data.Item1));
}
