using ShopFlow.Ordering.Application.Fulfilment;

namespace ShopFlow.Ordering.Application.Tests.Fulfilment;

/// <summary>Lab 31: the saga's state machine, row by row — no Wolverine, like OrderLifecycle (Lab 21).</summary>
public class FulfilmentLifecycleTests
{
    [Theory]
    [InlineData(FulfilmentStep.ReservingStock, FulfilmentTrigger.StockReserved, FulfilmentStep.AwaitingPayment)]
    [InlineData(FulfilmentStep.ReservingStock, FulfilmentTrigger.StockUnavailable, FulfilmentStep.Cancelled)]
    [InlineData(FulfilmentStep.ReservingStock, FulfilmentTrigger.PaymentReceived, FulfilmentStep.ConfirmingStock)]
    [InlineData(FulfilmentStep.AwaitingPayment, FulfilmentTrigger.PaymentReceived, FulfilmentStep.ConfirmingStock)]
    [InlineData(FulfilmentStep.AwaitingPayment, FulfilmentTrigger.PaymentOverdue, FulfilmentStep.Cancelled)]
    [InlineData(FulfilmentStep.AwaitingPayment, FulfilmentTrigger.OrderCancelled, FulfilmentStep.Cancelled)]
    [InlineData(FulfilmentStep.ConfirmingStock, FulfilmentTrigger.StockConfirmed, FulfilmentStep.ReadyToShip)]
    [InlineData(FulfilmentStep.ConfirmingStock, FulfilmentTrigger.StockLost, FulfilmentStep.Refunded)]
    public void Allowed_moves(FulfilmentStep from, FulfilmentTrigger trigger, FulfilmentStep to) =>
        FulfilmentLifecycle.Next(from, trigger).ShouldBe(to);

    [Theory]
    [InlineData(FulfilmentStep.AwaitingPayment, FulfilmentTrigger.StockReserved)]   // a duplicate reply
    [InlineData(FulfilmentStep.ConfirmingStock, FulfilmentTrigger.PaymentOverdue)]  // the deadline after the payment
    [InlineData(FulfilmentStep.ConfirmingStock, FulfilmentTrigger.OrderCancelled)]  // a paid order is refunded, not cancelled
    [InlineData(FulfilmentStep.ReservingStock, FulfilmentTrigger.StockLost)]        // a reply to a question never asked
    public void Late_duplicate_or_out_of_order_messages_have_no_move(FulfilmentStep from, FulfilmentTrigger trigger) =>
        FulfilmentLifecycle.Next(from, trigger).ShouldBeNull();

    [Fact]
    public void The_process_ends_ready_to_ship_cancelled_or_refunded() =>
        Enum.GetValues<FulfilmentStep>().Where(FulfilmentLifecycle.IsFinal)
            .ShouldBe([FulfilmentStep.ReadyToShip, FulfilmentStep.Cancelled, FulfilmentStep.Refunded], ignoreOrder: true);

    [Fact]
    public void Every_step_can_be_reached_and_every_unfinished_step_has_a_way_out()
    {
        var reachable = FulfilmentLifecycle.Transitions.Select(t => t.To).Append(FulfilmentStep.ReservingStock).ToHashSet();
        reachable.ShouldBe(Enum.GetValues<FulfilmentStep>(), ignoreOrder: true);
        // No step waits forever: each non-final step has a compensating exit (cancel or refund).
        foreach (var step in Enum.GetValues<FulfilmentStep>().Where(s => !FulfilmentLifecycle.IsFinal(s)))
            FulfilmentLifecycle.Transitions.ShouldContain(t => t.From == step
                && (t.To == FulfilmentStep.Cancelled || t.To == FulfilmentStep.Refunded), $"{step} has no compensation");
    }
}
