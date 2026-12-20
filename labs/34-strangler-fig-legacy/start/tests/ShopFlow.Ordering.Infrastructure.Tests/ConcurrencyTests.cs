using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Catalog;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Ordering.Application;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Infrastructure.Payments;
using ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

namespace ShopFlow.Ordering.Infrastructure.Tests;

/// <summary>
/// Lab 18 — ticket SF-1401: two customer-service agents refund 3.000.000 đ on the same 4.500.000 đ order at the same
/// moment. Each one loaded the order BEFORE the other saved, so each sees "4.500.000 đ refundable" and passes the
/// invariant. Without optimistic concurrency both commits succeed: 6.000.000 đ leaves the company.
/// </summary>
[Collection(PostgresCollection.Name)]
public class ConcurrencyTests(PostgresFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<OrderId> PaidOrderOf(decimal amount)
    {
        await using var db = postgres.NewDbContext();
        var order = Order.StartCheckout(CustomerId.New(), new Email("an@example.com"));
        order.AddLine(new Sku("APP-PRO2"), new Quantity(1), Money.Vnd(amount));
        order.Place();
        order.ConfirmPayment(order.AmountDue);
        await new EfOrderRepository(db).AddAsync(order);
        await db.SaveChangesAsync();
        return order.Id;
    }

    private ServiceProvider Services() => new ServiceCollection()
        .AddOrderingApplication()
        .AddOrderingInfrastructure(postgres.ConnectionString).AddCatalogModule().AddInventoryModule(postgres.ConnectionString)
        .AddWolverineOutboxOf(postgres)
        .BuildServiceProvider();

    [Fact]
    public async Task The_second_of_two_overlapping_saves_is_refused()
    {
        var id = await PaidOrderOf(4_500_000m);
        await using var agentA = postgres.NewDbContext();
        await using var agentB = postgres.NewDbContext();
        var seenByA = (await new EfOrderRepository(agentA).GetAsync(id, Ct))!;   // both read the SAME version
        var seenByB = (await new EfOrderRepository(agentB).GetAsync(id, Ct))!;

        seenByA.Refund(Money.Vnd(3_000_000m), "A").IsSuccess.ShouldBeTrue();
        seenByB.Refund(Money.Vnd(3_000_000m), "B").IsSuccess.ShouldBeTrue();   // the invariant cannot see A's refund
        await postgres.UnitOfWork(agentA, NoEvents.Instance).SaveChangesAsync(Ct);

        await Should.ThrowAsync<ConcurrencyConflictException>(() => postgres.UnitOfWork(agentB, NoEvents.Instance).SaveChangesAsync());

        await using var check = postgres.NewDbContext();
        (await new EfOrderRepository(check).GetAsync(id, Ct))!.RefundedAmount.ShouldBe(Money.Vnd(3_000_000m));
    }

    [Fact]
    public async Task Two_agents_refunding_at_once_send_the_money_back_only_once()
    {
        var id = await PaidOrderOf(4_500_000m);
        await using var services = Services();
        await using var agentA = services.CreateAsyncScope();
        await using var agentB = services.CreateAsyncScope();

        // Agent A opened the order (it is now tracked by A's DbContext — A's request is "in progress")…
        await agentA.ServiceProvider.GetRequiredService<IOrderRepository>().GetAsync(id, Ct);
        // …agent B refunds and commits first…
        var b = await agentB.ServiceProvider.GetRequiredService<IDispatcher>()
            .SendAsync(new RefundOrderCommand(id.Value, 3_000_000m, "B: damaged"), Ct);
        // …then A's refund runs on the version A loaded.
        var a = await agentA.ServiceProvider.GetRequiredService<IDispatcher>()
            .SendAsync(new RefundOrderCommand(id.Value, 3_000_000m, "A: damaged"), Ct);

        b.IsSuccess.ShouldBeTrue();
        a.IsFailure.ShouldBeTrue();
        a.Error.Code.ShouldBe("concurrency.conflict");
        services.GetRequiredService<InMemoryPaymentGateway>().Refunds.Where(r => r.OrderId == id)
            .Sum(r => r.Amount.Amount).ShouldBe(3_000_000m);
    }

    [Fact]
    public async Task After_a_conflict_running_the_use_case_again_on_fresh_data_re_checks_the_invariant()
    {
        var id = await PaidOrderOf(4_500_000m);
        await using var services = Services();
        await using (var first = services.CreateAsyncScope())
            (await first.ServiceProvider.GetRequiredService<IDispatcher>()
                .SendAsync(new RefundOrderCommand(id.Value, 3_000_000m, "B"), Ct)).IsSuccess.ShouldBeTrue();

        await using var retry = services.CreateAsyncScope();   // NEW scope = new DbContext = the latest version
        var again = await retry.ServiceProvider.GetRequiredService<IDispatcher>()
            .SendAsync(new RefundOrderCommand(id.Value, 3_000_000m, "A, retried"), Ct);

        again.Error.Code.ShouldBe("order.refund_exceeds_paid");   // the right answer — not a second refund
    }

    [Fact]
    public async Task Saving_twice_in_a_row_from_the_same_context_is_not_a_conflict()
    {
        var id = await PaidOrderOf(4_500_000m);
        await using var db = postgres.NewDbContext();
        var order = (await new EfOrderRepository(db).GetAsync(id, Ct))!;

        order.Refund(Money.Vnd(1_000_000m), "1");
        await postgres.UnitOfWork(db, NoEvents.Instance).SaveChangesAsync(Ct);
        order.Refund(Money.Vnd(1_000_000m), "2");
        await postgres.UnitOfWork(db, NoEvents.Instance).SaveChangesAsync(Ct);   // EF refreshed the version after the 1st save

        order.RefundedAmount.ShouldBe(Money.Vnd(2_000_000m));
    }

    private sealed class NoEvents : ShopFlow.BuildingBlocks.Application.IDomainEventDispatcher
    {
        public static readonly NoEvents Instance = new();

        public Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken ct = default) => Task.CompletedTask;
    }
}
