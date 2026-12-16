using ShopFlow.Ordering.Contracts;

namespace ShopFlow.Ordering.Application.Tests.Modules;

/// <summary>
/// Lab 27: Ordering, Catalog and Inventory composed like the Bootstrapper does it. Ordering talks to Inventory twice: a
/// SYNCHRONOUS question before placing (IInventoryModule.FindShortagesAsync) and an ASYNCHRONOUS fact after committing
/// (OrderPlacedIntegrationEvent → Inventory reserves). Assertions go through Inventory's CONTRACT too.
/// Lab 29: the fact travels through Wolverine (<see cref="ModularMonolith"/>); the tracked session waits for it.
/// </summary>
public class ModuleCommunicationTests
{
    [Fact]
    public async Task Placing_an_order_reserves_its_stock_in_the_Inventory_module()
    {
        await using var shop = await ModularMonolith.StartAsync();
        var customer = await shop.CustomerWithCartAsync("IP16-128", 3);

        var (placed, messages) = await shop.CheckoutAsync(customer);

        placed.ShouldSucceed();
        messages.Executed.SingleMessage<OrderPlacedIntegrationEvent>().Items.ShouldBe([new OrderedItem("IP16-128", 3)]);
        var stock = await shop.StockAsync("IP16-128");
        stock.Reserved.ShouldBe(3);
        stock.Available.ShouldBe(47);   // 50 in the demo stock
    }

    [Fact]
    public async Task Cancelling_the_order_gives_the_stock_back()
    {
        await using var shop = await ModularMonolith.StartAsync();
        var customer = await shop.CustomerWithCartAsync("IP16-128", 3);
        var orderId = (await shop.CheckoutAsync(customer)).Result.ShouldSucceed();

        (await shop.CancelAsync(orderId, customer)).Result.ShouldSucceed();

        (await shop.StockAsync("IP16-128")).Reserved.ShouldBe(0);
    }

    [Fact]
    public async Task An_order_for_more_than_the_stock_is_refused_before_it_is_placed()
    {
        await using var shop = await ModularMonolith.StartAsync();
        var customer = await shop.CustomerWithCartAsync("IP16-PRO-1TB", 3);   // flash-sale item: only 2 in stock

        var (refused, messages) = await shop.CheckoutAsync(customer);

        refused.ShouldFailWith("order.out_of_stock");
        messages.Sent.MessagesOf<OrderPlacedIntegrationEvent>().ShouldBeEmpty();
        (await shop.StockAsync("IP16-PRO-1TB")).Reserved.ShouldBe(0);
    }

    [Fact]
    public async Task Ordering_publishes_the_lines_in_its_integration_event()
    {
        await using var shop = await ModularMonolith.StartAsync();
        var customer = await shop.CustomerWithCartAsync("CASE-01", 2);

        var (placed, messages) = await shop.CheckoutAsync(customer);

        var published = messages.Sent.SingleMessage<OrderPlacedIntegrationEvent>();
        published.OrderId.ShouldBe(placed.ShouldSucceed());
        published.CustomerId.ShouldBe(customer);
        published.Items.ShouldBe([new OrderedItem("CASE-01", 2)]);
    }
}
