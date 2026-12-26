using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Tests.Orders;

/// <summary>Lab 37: the rules behind the bulk jobs are ordinary domain rules — tested here, without a database.</summary>
public class BulkRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 26, 9, 0, 0, TimeSpan.Zero);
    private static readonly MarketplaceReference Reference = new("chomay", "CM-1");

    private static Result<Order> Import(params OrderLine[] lines) =>
        Order.ImportFromMarketplace(Reference, CustomerId.New(), new Email("buyer@example.com"), lines, Now);

    private static OrderLine Line(string sku, int quantity, decimal price) => new(new Sku(sku), new Quantity(quantity), Money.Vnd(price));

    [Fact]
    public void An_imported_order_keeps_the_price_the_marketplace_agreed_with_the_buyer()
    {
        var order = Import(Line("CASE-01", 2, 120_000m)).ShouldSucceed();

        order.Status.ShouldBe(OrderStatus.AwaitingPayment);
        order.AmountDue.ShouldBe(Money.Vnd(240_000m));
        order.PlacedAt.ShouldBe(Now);
    }

    [Fact]
    public void An_imported_order_is_a_different_fact_from_a_placed_one()
    {
        var order = Import(Line("CASE-01", 1, 120_000m)).ShouldSucceed();

        // Not OrderPlaced: its handlers send an e-mail and clear a cart — 5 000 times for a file of 5 000 orders.
        order.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<MarketplaceOrderImported>().Reference.ShouldBe(Reference);
    }

    [Fact]
    public void An_import_cannot_go_around_the_invariants_of_an_order()
    {
        Import().ShouldFailWith(OrderErrors.Empty);
        Import(Line("GIFT-CARD", 1, 0m)).ShouldFailWith(OrderErrors.ZeroTotal);
        Import(Line("CASE-01", 1, 100_000m), Line("CASE-01", 1, 90_000m)).ShouldFailWith("order.sku_different_price");
    }

    [Theory]
    [InlineData("ChoMay", " cm-1 ", true)]    // normalised: the same order, however it is typed
    [InlineData("chomay", "", false)]
    [InlineData("cho:may", "CM-1", false)]    // the colon separates the two parts
    public void A_marketplace_reference_is_normalised(string marketplace, string orderNo, bool valid)
    {
        MarketplaceReference.IsValid(marketplace, orderNo).ShouldBe(valid);
        if (!valid) return;
        new MarketplaceReference(marketplace, orderNo).ShouldBe(Reference);
        MarketplaceReference.Parse(Reference.ToString()).ShouldBe(Reference);
    }

    [Theory]
    [InlineData(OrderStatus.Delivered, 731, true)]
    [InlineData(OrderStatus.Refunded, 731, true)]
    [InlineData(OrderStatus.Delivered, 729, false)]   // not old enough
    [InlineData(OrderStatus.Paid, 731, false)]        // old, but not closed
    public void Only_an_old_and_closed_order_can_be_archived(OrderStatus status, int ageInDays, bool archivable)
    {
        var builder = OrderBuilder.AnOrder().PlacedAt(Now.AddDays(-ageInDays));
        var order = (status switch
        {
            OrderStatus.Delivered => builder.Delivered(),
            OrderStatus.Refunded => builder.Refunded(),
            _ => builder.Paid(),
        }).Build();

        order.Archive(Now).IsSuccess.ShouldBe(archivable);
        order.ArchivedAt.ShouldBe(archivable ? Now : null);
    }

    [Fact]
    public void An_order_is_archived_only_once()
    {
        var order = OrderBuilder.AnOrder().PlacedAt(Now.AddYears(-3)).Delivered().Build();
        order.Archive(Now).ShouldSucceed();
        order.Archive(Now.AddDays(1)).ShouldFailWith(OrderErrors.NotArchivable);
        order.ArchivedAt.ShouldBe(Now);
    }
}
