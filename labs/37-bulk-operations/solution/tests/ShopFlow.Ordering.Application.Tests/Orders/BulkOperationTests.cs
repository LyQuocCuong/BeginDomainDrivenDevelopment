using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Application.Behaviors;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Catalog;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Ordering.Application.Notifications;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Application.Orders.Marketplace;
using ShopFlow.Ordering.Contracts;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Infrastructure;
using ShopFlow.Ordering.Infrastructure.Messaging;
using ShopFlow.Ordering.Infrastructure.Notifications;
using ShopFlow.Ordering.Infrastructure.Persistence;

namespace ShopFlow.Ordering.Application.Tests.Orders;

/// <summary>Lab 37 — bulk use cases on the in-memory adapters: what they decide. How fast they are: Infrastructure.Tests.</summary>
public class BulkOperationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 26, 9, 0, 0, TimeSpan.Zero);
    private readonly ServiceProvider _services;

    public BulkOperationTests() => _services = new ServiceCollection().AddOrderingApplication().AddOrderingInfrastructure()
        .AddCatalogModule().AddInventoryModule().AddSingleton<TimeProvider>(new FakeTimeProvider(Now)).BuildServiceProvider();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private IDispatcher Dispatcher => _services.GetRequiredService<IDispatcher>();
    private InMemoryOrderRepository Orders => _services.GetRequiredService<InMemoryOrderRepository>();

    private static MarketplaceOrderRow Row(string orderNo, string email = "buyer@example.com", string sku = "CASE-01", int quantity = 1) =>
        new(orderNo, email, [new PlaceOrderLine(sku, quantity, 120_000m)]);

    private async Task<MarketplaceImportReport> Import(params MarketplaceOrderRow[] rows)
    {
        var id = (await Dispatcher.SendAsync(new ReceiveMarketplaceFileCommand("chomay", DemoCustomers.Gold.Value, rows), Ct)).ShouldSucceed();
        return (await Dispatcher.SendAsync(new ProcessMarketplaceImportCommand(id), Ct)).ShouldSucceed();
    }

    private async Task<int> StoredOrders() =>
        (await Dispatcher.QueryAsync(new ListOrdersQuery(DemoCustomers.Gold.Value, null, 1, 1), Ct)).ShouldSucceed().TotalCount;

    [Fact]
    public async Task One_bad_row_does_not_refuse_the_file()
    {
        var report = await Import(Row("CM-1"), Row("CM-2", email: "not an e-mail"), Row("CM-3", quantity: 0), Row("", sku: "CASE-01"), Row("CM-5"));

        report.ShouldSatisfyAllConditions(
            r => r.Imported.ShouldBe(2),
            r => r.Pending.ShouldBe(0),
            r => r.Rejected.ShouldBe([
                new RejectedRow(2, "CM-2", "marketplace.invalid_email"),
                new RejectedRow(3, "CM-3", "marketplace.invalid_line"),
                new RejectedRow(4, "", "marketplace.invalid_order_no")]));
        (await StoredOrders()).ShouldBe(2);
    }

    [Fact]
    public async Task The_same_order_is_never_imported_twice()
    {
        (await Import(Row("CM-1"), Row("cm-1"), Row("CM-2"))).Duplicates.ShouldBe(1);      // twice in one file

        var again = await Import(Row("CM-1"), Row("CM-2"), Row("CM-3"));                   // the file sent again, one row longer

        (again.Imported, again.Duplicates).ShouldBe((1, 2));
        (await StoredOrders()).ShouldBe(3);
    }

    [Fact]
    public async Task Stock_is_held_for_every_imported_order_but_nobody_gets_an_email()
    {
        await Import([.. Enumerable.Range(1, 250).Select(i => Row($"CM-{i}"))]);           // three chunks

        _services.GetRequiredService<InMemoryIntegrationEventLog>().Published.OfType<OrderPlacedIntegrationEvent>().Count().ShouldBe(250);
        _services.GetRequiredService<InMemoryEmailSender>().Sent.ShouldBeEmpty();
    }

    [Fact]
    public async Task An_unknown_import_is_not_found() =>
        (await Dispatcher.SendAsync(new ProcessMarketplaceImportCommand(Guid.NewGuid()), Ct)).ShouldFailWith(MarketplaceImportErrors.NotFound);

    [Fact]
    public async Task Archived_orders_leave_the_list_without_a_word_to_anyone()
    {
        var old = OrderBuilder.AnOrder().PlacedAt(Now.AddYears(-3)).Delivered().Build();
        var recent = OrderBuilder.AnOrder().PlacedAt(Now.AddDays(-9)).Delivered().Build();
        foreach (var order in new[] { old, recent })
        {
            order.PullDomainEvents();
            await Orders.AddAsync(order, Ct);
        }

        (await Dispatcher.SendAsync(new ArchiveClosedOrdersCommand(), Ct)).Archived.ShouldBe(1);

        old.DomainEvents.ShouldBeEmpty();
        (await Dispatcher.QueryAsync(new ListOrdersQuery(null, null, 1, 20), Ct)).ShouldSucceed()
            .Items.Select(o => o.Id).ShouldBe([recent.Id.Value]);
    }

    // ---- the chunk that failed ------------------------------------------------------------------------------------

    private sealed record Touch(IReadOnlyList<int> Items) : ICommand<Result<int>>;

    /// <summary>Someone else keeps changing item <paramref name="busy"/>: any chunk containing it cannot be saved.</summary>
    private sealed class BusyItem(int busy, Error? error = null) : IIsolatedDispatcher
    {
        public List<int[]> Sent { get; } = [];

        public Task<TResult> SendInOwnScopeAsync<TResult>(ICommand<TResult> command, CancellationToken ct = default)
        {
            var items = ((Touch)(object)command).Items;
            Sent.Add([.. items]);
            Result<int> result = items.Contains(busy) ? error ?? ConcurrencyConflict.Error : items.Count;
            return Task.FromResult((TResult)(object)result);
        }
    }

    [Fact]
    public async Task One_conflict_costs_one_item_not_the_whole_chunk()
    {
        var dispatcher = new BusyItem(busy: 5);

        var outcomes = await dispatcher.SendInChunksAsync(Enumerable.Range(1, 9), 3, items => new Touch(items), Ct);

        outcomes.Where(o => o.Outcome.IsFailure).SelectMany(o => o.Items).ShouldBe([5]);
        outcomes.Where(o => o.Outcome.IsSuccess).SelectMany(o => o.Items).ShouldBe([1, 2, 3, 4, 6, 7, 8, 9]);
        dispatcher.Sent.Count.ShouldBe(6);   // three chunks, and one of them again item by item
    }

    [Fact]
    public async Task Only_a_conflict_is_worth_a_second_try()
    {
        var dispatcher = new BusyItem(busy: 5, Error.Validation("validation.failed", "Same command, same answer."));

        await dispatcher.SendInChunksAsync(Enumerable.Range(1, 9), 3, items => new Touch(items), Ct);

        dispatcher.Sent.Count.ShouldBe(3);
    }
}
