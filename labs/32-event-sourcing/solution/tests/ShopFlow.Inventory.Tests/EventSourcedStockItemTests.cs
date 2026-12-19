using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Inventory.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Inventory.Tests;

/// <summary>Lab 32 — the StockItem as an event-sourced aggregate: its state is the fold of its events.</summary>
public class EventSourcedStockItemTests
{
    private const string Sku = "IP16-PRO-1TB";
    private static readonly Guid OrderA = Guid.NewGuid();
    private static readonly Guid OrderB = Guid.NewGuid();

    private static StockItem Replay(params IDomainEvent[] history) => StockItem.FromHistory(new Sku(Sku), history);

    [Fact]
    public void The_state_is_the_fold_of_the_events()
    {
        var item = Replay(
            new StockReceived(Sku, 10),
            new StockReserved(Sku, OrderA, 3, HoldUntil: null),
            new StockReserved(Sku, OrderB, 2, HoldUntil: null),
            new ReservationReleased(Sku, OrderB, 2, ReleaseReasons.Expired),
            new StockAdjusted(Sku, -1, AdjustmentReason.Damaged));

        item.OnHand.ShouldBe(9);
        item.Reserved.ShouldBe(3);
        item.Available.ShouldBe(6);
        item.Version.ShouldBe(5);
        item.PersistedVersion.ShouldBe(5);
        item.DomainEvents.ShouldBeEmpty();   // replayed events are history, not news
    }

    [Fact]
    public void A_decision_raises_an_event_which_the_aggregate_also_applies()
    {
        var item = Replay(new StockReceived(Sku, 5));

        item.Reserve(OrderA, new Quantity(2)).IsSuccess.ShouldBeTrue();

        item.Reserved.ShouldBe(2);
        item.DomainEvents.ShouldHaveSingleItem().ShouldBe(new StockReserved(Sku, OrderA, 2, HoldUntil: null));
        item.Version.ShouldBe(2);
        item.PersistedVersion.ShouldBe(1);   // the version the store must still be at when the event is appended
    }

    [Fact]
    public void Replaying_the_events_of_the_decisions_gives_the_same_state()
    {
        var item = StockItem.Track(new Sku(Sku));
        item.Receive(new Quantity(10));
        item.Reserve(OrderA, new Quantity(4), holdUntil: DateTimeOffset.UnixEpoch.AddDays(1));
        item.ReleaseExpired(DateTimeOffset.UnixEpoch.AddDays(2));
        item.Adjust(-3, AdjustmentReason.Stocktake);

        var replayed = Replay([.. item.DomainEvents]);

        (replayed.OnHand, replayed.Reserved, replayed.Version).ShouldBe((item.OnHand, item.Reserved, item.Version));
        replayed.OnHand.ShouldBe(7);   // "why is the stock 7?" — 10 received, 3 missing at the stocktake
    }

    [Fact]
    public void A_correction_is_a_new_event_and_the_wrong_receipt_stays_in_the_history()
    {
        var item = Replay(new StockReceived(Sku, 10));   // keyed as 10, the delivery note says 1

        item.Adjust(-9, AdjustmentReason.ReceiptCorrection).IsSuccess.ShouldBeTrue();

        item.OnHand.ShouldBe(1);
        item.DomainEvents.ShouldHaveSingleItem().ShouldBe(new StockAdjusted(Sku, -9, AdjustmentReason.ReceiptCorrection));
        Replay(new StockReceived(Sku, 10), item.DomainEvents.Single()).OnHand.ShouldBe(1);   // and it survives a reload
    }

    [Theory]
    [InlineData(0, "inventory.nothing_to_adjust")]
    [InlineData(-6, "inventory.adjustment_below_zero")]
    public void An_adjustment_that_makes_no_sense_is_refused(int delta, string code)
    {
        var item = Replay(new StockReceived(Sku, 5));

        item.Adjust(delta, AdjustmentReason.Stocktake).Error.Code.ShouldBe(code);
        item.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void Yesterdays_facts_replay_even_where_todays_rules_would_refuse_them()
    {
        // Quantity allows at most 999 units a time TODAY. A pallet of 1 200 was received before that rule existed:
        // the event is a fact, and Apply must not re-check it — or the stream can never be loaded again.
        var item = Replay(new StockReceived(Sku, 1_200), new StockReserved(Sku, OrderA, 5, HoldUntil: null));

        item.OnHand.ShouldBe(1_200);
        item.Available.ShouldBe(1_195);
    }

    [Fact]
    public void A_stocktake_may_find_fewer_units_than_are_reserved()
    {
        var item = Replay(
            new StockReceived(Sku, 5),
            new StockReserved(Sku, OrderA, 5, HoldUntil: null),
            new StockAdjusted(Sku, -2, AdjustmentReason.Lost));   // a fact, even though it breaks "Reserved ≤ OnHand"

        item.OnHand.ShouldBe(3);
        item.Reserved.ShouldBe(5);
        item.Available.ShouldBe(0);
        item.Reserve(OrderB, new Quantity(1)).IsFailure.ShouldBeTrue();   // the RULE lives in the decision
    }

    [Fact]
    public void A_snapshot_plus_the_events_after_it_equals_the_full_replay()
    {
        IDomainEvent[] history =
        [
            new StockReceived(Sku, 10),
            new StockReserved(Sku, OrderA, 3, HoldUntil: DateTimeOffset.UnixEpoch),
            new StockReservationConfirmed(Sku, OrderA, 3),
            new StockReserved(Sku, OrderB, 2, HoldUntil: null),
            new ReservationReleased(Sku, OrderB, 2, "cancelled"),
        ];
        var snapshot = Replay(history[..3]).ToSnapshot();

        var fromSnapshot = StockItem.FromSnapshot(snapshot);
        fromSnapshot.LoadFromHistory(history[3..]);

        var full = Replay(history);
        (fromSnapshot.OnHand, fromSnapshot.Reserved, fromSnapshot.Version).ShouldBe((full.OnHand, full.Reserved, full.Version));
        fromSnapshot.Reservations.ShouldBe(full.Reservations);
        snapshot.Version.ShouldBe(3);
    }

    [Fact]
    public void History_is_loaded_before_new_events_never_after()
    {
        var item = Replay(new StockReceived(Sku, 5));
        item.Reserve(OrderA, new Quantity(1));

        Should.Throw<InvalidOperationException>(() => item.LoadFromHistory([new StockReceived(Sku, 1)]));
    }
}
