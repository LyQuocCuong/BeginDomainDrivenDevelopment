using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Loyalty.Application;
using ShopFlow.Loyalty.Contracts;
using ShopFlow.Loyalty.Infrastructure;
using ShopFlow.Ordering.Contracts;
using ShopFlow.TestKit;

namespace ShopFlow.Loyalty.Tests;

/// <summary>
/// Lab 36 — the Loyalty MODULE as Ordering's events reach it: the real handlers, the real DI, in-memory adapters.
/// What it publishes is read from <see cref="LoyaltyEventLog"/> (no broker in a fast test).
/// </summary>
public sealed class LoyaltyHandlerTests : IAsyncDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly DateTimeOffset Now = new(2026, 12, 20, 9, 0, 0, TimeSpan.Zero);
    private readonly ServiceProvider _services;

    public LoyaltyHandlerTests()
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddLoyaltyModule();
        _services = services.BuildServiceProvider();
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    // A new scope and a new handler per message, as Wolverine does (TestKit, Lab 29).
    private Task DeliverAsync<T>(T integrationEvent) where T : class =>
        _services.DeliverAsync(typeof(EarnPointsWhenOrderPaid).Assembly, integrationEvent);

    private async Task<LoyaltyAccountDto?> MemberAsync(Guid customerId)
    {
        await using var scope = _services.CreateAsyncScope();
        var found = await scope.ServiceProvider.GetRequiredService<IDispatcher>().QueryAsync(new GetLoyaltyAccountQuery(customerId));
        return found.IsSuccess ? found.Value : null;
    }

    private IReadOnlyList<object> Published => _services.GetRequiredService<LoyaltyEventLog>().Published;

    private static OrderPaidIntegrationEvent Paid(Guid customer, decimal amount, Guid? order = null) =>
        new(Guid.CreateVersion7(), order ?? Guid.CreateVersion7(), Now, customer, amount, "VND");

    [Fact]
    public async Task A_first_paid_order_opens_a_regular_account_with_its_points()
    {
        var customer = Guid.CreateVersion7();

        await DeliverAsync(Paid(customer, 1_250_000m));

        var member = (await MemberAsync(customer)).ShouldNotBeNull();
        (member.Tier, member.Balance, member.NextTier, member.PointsToNextTier).ShouldBe(("Regular", 125, "Silver", 875));
        member.History.ShouldHaveSingleItem().Points.ShouldBe(125);
    }

    [Fact]
    public async Task A_redelivered_payment_earns_once()
    {
        var customer = Guid.CreateVersion7();
        var paid = Paid(customer, 1_000_000m);

        await DeliverAsync(paid);
        await DeliverAsync(paid);

        (await MemberAsync(customer))!.Balance.ShouldBe(100);
    }

    [Fact]
    public async Task A_payment_event_from_before_Lab_36_has_no_customer_and_earns_nothing()
    {
        var old = new OrderPaidIntegrationEvent(Guid.CreateVersion7(), Guid.CreateVersion7(), Now);   // the old 3-field shape

        await DeliverAsync(old);

        Published.ShouldBeEmpty();
    }

    [Fact]
    public async Task Reaching_a_tier_publishes_one_fact_for_Ordering()
    {
        var customer = Guid.CreateVersion7();

        await DeliverAsync(Paid(customer, 9_000_000m));    // 900 points: no new tier → nothing published
        Published.ShouldBeEmpty();

        await DeliverAsync(Paid(customer, 2_000_000m));    // 1.100 → Silver

        var changed = Published.ShouldHaveSingleItem().ShouldBeOfType<MembershipTierChangedIntegrationEvent>();
        (changed.CustomerId, changed.Tier, changed.PreviousTier).ShouldBe((customer, "Silver", "Regular"));
    }

    [Fact]
    public async Task A_refund_takes_the_points_back_and_shows_in_the_history()
    {
        var customer = Guid.CreateVersion7();
        var order = Guid.CreateVersion7();
        await DeliverAsync(Paid(customer, 2_000_000m, order));

        await DeliverAsync(new OrderRefundedIntegrationEvent(Guid.CreateVersion7(), order, customer, 500_000m, "VND", Now.AddDays(1)));

        var member = (await MemberAsync(customer))!;
        member.Balance.ShouldBe(150);
        member.History.Select(h => h.Points).ShouldBe([-50, 200]);   // newest first
    }

    [Fact]
    public async Task The_demo_gold_member_was_migrated_with_her_tier()
    {
        var linh = (await MemberAsync(DemoMembers.Gold.Value)).ShouldNotBeNull();

        (linh.Tier, linh.Balance, linh.NextTier).ShouldBe(("Gold", 5_000, "Platinum"));
    }

    [Fact]
    public async Task An_unknown_member_is_a_not_found()
    {
        await using var scope = _services.CreateAsyncScope();
        var found = await scope.ServiceProvider.GetRequiredService<IDispatcher>().QueryAsync(new GetLoyaltyAccountQuery(Guid.CreateVersion7()), Ct);

        found.Error.Type.ShouldBe(ErrorType.NotFound);
    }
}
