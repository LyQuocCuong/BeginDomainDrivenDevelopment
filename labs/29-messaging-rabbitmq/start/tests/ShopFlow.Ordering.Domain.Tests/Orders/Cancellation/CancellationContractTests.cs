using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Domain.Orders.Cancellation;

namespace ShopFlow.Ordering.Domain.Tests.Orders.Cancellation;

/// <summary>
/// Lab 26 — the cancellation rules agreed with Customer Service, as ONE table run against three designs.
/// Rows refused by the LIFECYCLE (paid, already cancelled) come first in every design; then who asks decides.
/// </summary>
public class CancellationContractTests
{
    private static readonly CustomerId Owner = CustomerId.New();
    private static readonly DateTimeOffset PlacedAt = new(2026, 12, 10, 9, 0, 0, TimeSpan.FromHours(7));

    private sealed record Row(Func<Order> Order, Requester Requester, string? Refusal, CancelledBy? By = null);

    private static OrderBuilder AnOrder() => OrderBuilder.AnOrder().For(Owner);

    private static readonly Dictionary<string, Row> Rows = new()
    {
        ["owner, awaiting payment"] = new(() => AnOrder().PlacedAt(PlacedAt).Build(), new CustomerAsks(Owner), null, CancelledBy.Customer),
        ["owner, draft"] = new(() => AnOrder().Build(), new CustomerAsks(Owner), null, CancelledBy.Customer),
        ["another customer"] = new(() => AnOrder().Placed().Build(), new CustomerAsks(CustomerId.New()), "order.not_found"),
        ["owner, paid"] = new(() => AnOrder().Paid().Build(), new CustomerAsks(Owner), "order.already_paid"),
        ["agent with a reason"] = new(() => AnOrder().Placed().Build(), new AgentAsks("agent-07", "Customer called"), null, CancelledBy.Support),
        ["agent without a reason"] = new(() => AnOrder().Placed().Build(), new AgentAsks("agent-07", "  "), "order.reason_required"),
        ["agent, shipped"] = new(() => AnOrder().Shipped().Build(), new AgentAsks("agent-07", "Customer called"), "order.already_paid"),
        ["system, 25 hours unpaid"] = new(() => AnOrder().PlacedAt(PlacedAt).Build(), new SystemAsks(PlacedAt.AddHours(25)), null, CancelledBy.System),
        ["system, exactly 24 hours"] = new(() => AnOrder().PlacedAt(PlacedAt).Build(), new SystemAsks(PlacedAt.AddHours(24)), null, CancelledBy.System),
        ["system, 23 hours unpaid"] = new(() => AnOrder().PlacedAt(PlacedAt).Build(), new SystemAsks(PlacedAt.AddHours(23)), "order.not_overdue"),
        ["system, no placement time"] = new(() => AnOrder().Placed().Build(), new SystemAsks(PlacedAt.AddDays(30)), "order.not_overdue"),
        ["anyone, already cancelled"] = new(() => AnOrder().Cancelled().Build(), new AgentAsks("agent-07", "Again"), "order.already_cancelled"),
    };

    public static TheoryData<string, string> Cases()
    {
        var data = new TheoryData<string, string>();
        foreach (var design in new[] { "policy", "switch", "visitor" })
        foreach (var row in Rows.Keys)
            data.Add(design, row);
        return data;
    }

    private static ICancellationDesign Design(string name) => name switch
    {
        "policy" => new PolicyDesign(),
        "switch" => new SwitchDesign(),
        _ => new VisitorDesign(),
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void Every_design_follows_the_agreed_rules(string design, string row)
    {
        var (makeOrder, requester, refusal, by) = Rows[row];
        var order = makeOrder();
        var before = order.Status;
        order.PullDomainEvents();

        var result = Design(design).Cancel(order, requester);

        if (refusal is null)
        {
            result.ShouldSucceed();
            order.Status.ShouldBe(OrderStatus.Cancelled);
            order.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<OrderCancelled>().CancelledBy.ShouldBe(by!.Value);
        }
        else
        {
            result.ShouldFailWith(refusal);
            order.Status.ShouldBe(before);
            order.DomainEvents.ShouldBeEmpty();
        }
    }
}
