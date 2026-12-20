using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Domain.Tests.Orders.Lifecycle;

/// <summary>
/// Lab 21 — ONE contract, four implementations. 110 (status, trigger) questions each; every wrong answer is listed by
/// name, so "forgot a branch" reads like "Delivered --RequestReturn--> expected ReturnRequested, got refused".
/// </summary>
public class LifecycleContractTests
{
    public static TheoryData<string> Models => ["switch", "state pattern", "stateless", "table"];

    private static ILifecycleModel Model(string name) => name switch
    {
        "switch" => new SwitchLifecycle(),
        "state pattern" => new StatePatternLifecycle(),
        "stateless" => new StatelessLifecycle(),
        _ => new TableLifecycle(),
    };

    [Theory]
    [MemberData(nameof(Models))]
    public void Every_implementation_matches_the_signed_off_lifecycle_exactly(string name)
    {
        var model = Model(name);

        var mistakes = ApprovedLifecycle.AllPairs()
            .Select(p => (p.From, p.Trigger, Expected: ApprovedLifecycle.Expected(p.From, p.Trigger), Actual: model.Fire(p.From, p.Trigger)))
            .Where(r => r.Expected != r.Actual)
            .Select(r => $"{r.From} --{r.Trigger}--> expected {(object?)r.Expected ?? "refused"}, got {(object?)r.Actual ?? "refused"}")
            .ToList();

        mistakes.ShouldBeEmpty($"{name}:\n  " + string.Join("\n  ", mistakes));
    }

    [Fact]
    public void Stateless_guards_a_transition_with_PermitIf()
    {
        var windowClosed = new StatelessLifecycle(returnWindowOpen: () => false);

        windowClosed.Fire(OrderStatus.Delivered, OrderTrigger.RequestReturn).ShouldBeNull();
        new StatelessLifecycle().Fire(OrderStatus.Delivered, OrderTrigger.RequestReturn).ShouldBe(OrderStatus.ReturnRequested);
    }

    [Fact]
    public void Stateless_draws_its_own_diagram()
    {
        var dot = new StatelessLifecycle().ToDotGraph();

        dot.ShouldContain("digraph");
        dot.ShouldContain("ReturnRequested");
        dot.ShouldContain("within 7 days");   // the guard's description appears on the edge
    }
}
