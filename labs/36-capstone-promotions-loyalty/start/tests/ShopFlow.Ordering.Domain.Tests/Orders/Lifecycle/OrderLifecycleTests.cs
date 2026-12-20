using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Domain.Tests.Orders.Lifecycle;

/// <summary>Lab 21: properties of the production table that a list of rows alone would not reveal.</summary>
public class OrderLifecycleTests
{
    [Fact]
    public void Every_status_can_be_reached_from_Draft()
    {
        var reached = new HashSet<OrderStatus> { OrderStatus.Draft };
        var frontier = new Queue<OrderStatus>([OrderStatus.Draft]);
        while (frontier.TryDequeue(out var status))
            foreach (var t in OrderLifecycle.Transitions.Where(t => t.From == status))
                if (reached.Add(t.To)) frontier.Enqueue(t.To);

        reached.ShouldBe(Enum.GetValues<OrderStatus>(), ignoreOrder: true);
    }

    [Fact]
    public void Only_Cancelled_and_Refunded_end_the_life_of_an_order() =>
        Enum.GetValues<OrderStatus>().Where(OrderLifecycle.IsFinal)
            .ShouldBe([OrderStatus.Refunded, OrderStatus.Cancelled], ignoreOrder: true);

    [Fact]
    public void A_status_and_a_trigger_lead_to_at_most_one_place() =>
        OrderLifecycle.Transitions.GroupBy(t => (t.From, t.Trigger)).Where(g => g.Count() > 1).ShouldBeEmpty();

    [Fact]
    public void The_order_tells_what_can_be_done_next() =>
        OrderBuilder.AnOrder().Delivered().Build().PermittedTriggers.ShouldBe([OrderTrigger.RequestReturn]);

    [Fact]
    public void The_documented_diagram_is_the_one_the_code_runs()
    {
        // docs/order-lifecycle.md is what BAs and support read. If the table changes, regenerate it (the test prints it).
        var doc = File.ReadAllText(Path.Combine(SolutionRoot(), "docs", "order-lifecycle.md")).ReplaceLineEndings("\n");
        var mermaid = OrderLifecycle.ToMermaid();

        doc.ShouldContain(mermaid, customMessage: "docs/order-lifecycle.md is out of date. Paste:\n" + mermaid);
    }

    private static string SolutionRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !dir.EnumerateFiles("*.slnx").Any()) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("ShopFlow.slnx not found");
    }
}
