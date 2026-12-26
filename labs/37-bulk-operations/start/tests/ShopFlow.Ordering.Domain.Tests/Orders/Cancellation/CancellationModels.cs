using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Domain.Orders.Cancellation;

namespace ShopFlow.Ordering.Domain.Tests.Orders.Cancellation;

// Lab 26 — three ways to answer "may THIS requester cancel THIS order?", run against one contract table.
// Only (1) is production code; (2) and (3) live here to be compared.

/// <summary>Who asks. A closed hierarchy, so designs (2) and (3) can branch on it.</summary>
public abstract record Requester
{
    public abstract T Accept<T>(IRequesterVisitor<T> visitor);   // for design (3)
}

public sealed record CustomerAsks(CustomerId Id, string? Reason = null) : Requester
{
    public override T Accept<T>(IRequesterVisitor<T> visitor) => visitor.Visit(this);
}

public sealed record AgentAsks(string AgentId, string? Reason) : Requester
{
    public override T Accept<T>(IRequesterVisitor<T> visitor) => visitor.Visit(this);
}

public sealed record SystemAsks(DateTimeOffset Now) : Requester
{
    public override T Accept<T>(IRequesterVisitor<T> visitor) => visitor.Visit(this);
}

public interface ICancellationDesign
{
    Result Cancel(Order order, Requester requester);
}

/// <summary>(1) Production: a POLICY per requester, handed to the order, which hands itself back (double dispatch).</summary>
public sealed class PolicyDesign : ICancellationDesign
{
    public Result Cancel(Order order, Requester requester) => order.Cancel(requester switch
    {
        CustomerAsks c => new CustomerCancellation(c.Id, c.Reason),
        AgentAsks a => new SupportCancellation(a.AgentId, a.Reason),
        SystemAsks s => new OverduePaymentCancellation(s.Now),
        _ => throw new ArgumentOutOfRangeException(nameof(requester)),
    });
}

/// <summary>
/// (2) One method, one switch on who asks — the rule lives OUTSIDE the order (in a handler, an endpoint…), which then
/// has to call Cancel with a policy that allows everything. Works, until a second caller forgets the switch.
/// </summary>
public sealed class SwitchDesign : ICancellationDesign
{
    public Result Cancel(Order order, Requester requester)
    {
        if (order.Status == OrderStatus.Cancelled) return OrderErrors.AlreadyCancelled;
        if (!order.PermittedTriggers.Contains(OrderTrigger.Cancel)) return OrderErrors.AlreadyPaid;

        Result decision = requester switch
        {
            CustomerAsks c => order.CustomerId == c.Id ? Result.Success() : OrderErrors.NotFound,
            AgentAsks a => string.IsNullOrWhiteSpace(a.Reason) ? OrderErrors.ReasonRequired : Result.Success(),
            SystemAsks s => order.PlacedAt is { } placed && s.Now - placed >= TimeSpan.FromHours(24)
                ? Result.Success()
                : OrderErrors.NotOverdue(order.PlacedAt + TimeSpan.FromHours(24)),
            _ => throw new ArgumentOutOfRangeException(nameof(requester)),
        };
        return decision.IsFailure ? decision : order.Cancel(Unchecked.For(requester));
    }
}

/// <summary>(3) VISITOR: the requester accepts a visitor that holds the order — another form of double dispatch.</summary>
public interface IRequesterVisitor<out T>
{
    T Visit(CustomerAsks customer);
    T Visit(AgentAsks agent);
    T Visit(SystemAsks system);
}

public sealed class VisitorDesign : ICancellationDesign
{
    public Result Cancel(Order order, Requester requester)
    {
        if (order.Status == OrderStatus.Cancelled) return OrderErrors.AlreadyCancelled;
        if (!order.PermittedTriggers.Contains(OrderTrigger.Cancel)) return OrderErrors.AlreadyPaid;

        var decision = requester.Accept(new CancellationRules(order));
        return decision.IsFailure ? decision : order.Cancel(Unchecked.For(requester));
    }

    private sealed class CancellationRules(Order order) : IRequesterVisitor<Result>
    {
        public Result Visit(CustomerAsks customer) => order.CustomerId == customer.Id ? Result.Success() : OrderErrors.NotFound;

        public Result Visit(AgentAsks agent) =>
            string.IsNullOrWhiteSpace(agent.Reason) ? OrderErrors.ReasonRequired : Result.Success();

        public Result Visit(SystemAsks system) =>
            order.PlacedAt is { } placed && system.Now - placed >= TimeSpan.FromHours(24)
                ? Result.Success()
                : OrderErrors.NotOverdue(order.PlacedAt + TimeSpan.FromHours(24));
    }
}

/// <summary>A policy that allows everything — what designs (2) and (3) need once they decided outside the order.</summary>
internal sealed class Unchecked(CancelledBy cancelledBy, string reason) : ICancellationPolicy
{
    public CancelledBy CancelledBy => cancelledBy;

    public string Reason => reason;

    public Result Allows(Order order) => Result.Success();

    public static Unchecked For(Requester requester) => requester switch
    {
        CustomerAsks c => new(CancelledBy.Customer, c.Reason ?? "Cancelled by the customer"),
        AgentAsks a => new(CancelledBy.Support, a.Reason!.Trim()),
        _ => new(CancelledBy.System, "Payment not received within 24 hours"),
    };
}
