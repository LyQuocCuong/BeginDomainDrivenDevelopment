using ShopFlow.Inventory.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Inventory.Tests;

public class StockItemTests
{
    private static readonly Guid OrderA = Guid.NewGuid();
    private static readonly Guid OrderB = Guid.NewGuid();

    private static StockItem WithOnHand(int units)
    {
        var item = StockItem.Track(new Sku("IP16-PRO-1TB"));
        item.Receive(new Quantity(units));
        item.PullDomainEvents();
        return item;
    }

    [Fact]
    public void Reserving_holds_units_without_removing_them_from_the_shelf()
    {
        var item = WithOnHand(5);

        item.Reserve(OrderA, new Quantity(2)).IsSuccess.ShouldBeTrue();

        item.OnHand.ShouldBe(5);
        item.Reserved.ShouldBe(2);
        item.Available.ShouldBe(3);
        item.PullDomainEvents().ShouldHaveSingleItem().ShouldBeOfType<StockReserved>().Quantity.ShouldBe(2);
    }

    [Fact]
    public void Stock_cannot_be_oversold()
    {
        var item = WithOnHand(2);
        item.Reserve(OrderA, new Quantity(2));

        var second = item.Reserve(OrderB, new Quantity(1));

        second.IsFailure.ShouldBeTrue();
        second.Error.Code.ShouldBe("inventory.insufficient_stock");
        item.Reserved.ShouldBe(2);
    }

    [Fact]
    public void The_same_order_is_reserved_only_once()
    {
        var item = WithOnHand(5);
        item.Reserve(OrderA, new Quantity(2));

        item.Reserve(OrderA, new Quantity(2)).IsSuccess.ShouldBeTrue();   // a duplicated event

        item.Reserved.ShouldBe(2);
    }

    [Fact]
    public void Releasing_gives_back_exactly_what_the_order_held_and_only_once()
    {
        var item = WithOnHand(5);
        item.Reserve(OrderA, new Quantity(2));
        item.Reserve(OrderB, new Quantity(1));

        item.Release(OrderA);
        item.Release(OrderA);

        item.Reserved.ShouldBe(1);
        item.PullDomainEvents().OfType<ReservationReleased>().ShouldHaveSingleItem().Quantity.ShouldBe(2);
    }

    [Fact]
    public void Receiving_goods_makes_them_available()
    {
        var item = WithOnHand(2);
        item.Reserve(OrderA, new Quantity(2));

        item.Receive(new Quantity(10));

        item.Available.ShouldBe(10);
    }
}
