using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Domain.Tests.TestSupport;

namespace ShopFlow.Ordering.Domain.Tests.Orders;

public class OrderPlacementTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 9, 0, 0, TimeSpan.FromHours(7));   // Lab 26: Place takes the shop's local time

    private static Order Draft(decimal unitPrice)
    {
        var order = Order.StartCheckout(CustomerId.New(), new Email("linh@example.com"));
        order.AddLine(new Sku("APP-PRO2"), new Quantity(1), Money.Vnd(unitPrice));
        return order;
    }

    [Fact]
    public void Placing_with_the_pricing_service_freezes_the_quote_on_the_order()
    {
        var order = Draft(1_000_000m);

        order.Place(new PricingService(), CustomerMother.Linh(MembershipTier.Gold), null, Now);

        order.Price.ShouldNotBeNull().Discount.ShouldBe(Money.Vnd(50_000m));
        order.AmountDue.ShouldBe(Money.Vnd(950_000m));
    }

    [Fact]
    public void The_customer_must_pay_the_amount_due_not_the_subtotal()
    {
        var order = Draft(300_000m);
        order.Place(new PricingService(), CustomerMother.Linh(MembershipTier.Regular), null, Now);   // + 30.000 shipping

        order.ConfirmPayment(Money.Vnd(300_000m)).ShouldFailWith("order.amount_mismatch");
        order.ConfirmPayment(Money.Vnd(330_000m));
        order.Status.ShouldBe(OrderStatus.Paid);
    }

    [Fact]
    public void A_draft_has_no_price_yet() => Draft(1m).Price.ShouldBeNull();

    [Fact]
    public void An_order_cannot_be_priced_again_once_placed()
    {
        var order = Draft(1_000_000m);
        order.Place(new PricingService(), CustomerMother.Linh(MembershipTier.Regular), null, Now);

        order.Place(new PricingService(), CustomerMother.Linh(MembershipTier.Gold), null, Now).ShouldFailWith("order.lines_locked");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void A_customer_with_fewer_than_3_unpaid_orders_may_order_again(int unpaid) =>
        new UnpaidOrdersPolicy().CheckCustomerMayPlaceAnother(unpaid).ShouldSucceed();

    [Fact]
    public void A_customer_with_3_unpaid_orders_must_pay_or_cancel_one_first() =>
        new UnpaidOrdersPolicy().CheckCustomerMayPlaceAnother(3).ShouldFailWith(OrderErrors.TooManyUnpaidOrders);
}
