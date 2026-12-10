using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Tests.Ordering;

public class OrderPlacementTests
{
    private static readonly DateOnly Today = new(2026, 12, 10);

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

        order.Place(new PricingService(), CustomerTier.Gold, null, Today);

        order.Price.ShouldNotBeNull().Discount.ShouldBe(Money.Vnd(50_000m));
        order.AmountDue.ShouldBe(Money.Vnd(950_000m));
    }

    [Fact]
    public void The_customer_must_pay_the_amount_due_not_the_subtotal()
    {
        var order = Draft(300_000m);
        order.Place(new PricingService(), CustomerTier.Regular, null, Today);   // + 30.000 shipping

        Should.Throw<DomainException>(() => order.ConfirmPayment(Money.Vnd(300_000m)));
        order.ConfirmPayment(Money.Vnd(330_000m));
        order.Status.ShouldBe(OrderStatus.Paid);
    }

    [Fact]
    public void A_draft_has_no_price_yet() => Draft(1m).Price.ShouldBeNull();

    [Fact]
    public void An_order_cannot_be_priced_again_once_placed()
    {
        var order = Draft(1_000_000m);
        order.Place(new PricingService(), CustomerTier.Regular, null, Today);

        Should.Throw<DomainException>(() => order.Place(new PricingService(), CustomerTier.Gold, null, Today));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void A_customer_with_fewer_than_3_unpaid_orders_may_order_again(int unpaid) =>
        Should.NotThrow(() => new UnpaidOrdersPolicy().EnsureCustomerMayPlaceAnother(unpaid));

    [Fact]
    public void A_customer_with_3_unpaid_orders_must_pay_or_cancel_one_first() =>
        Should.Throw<DomainException>(() => new UnpaidOrdersPolicy().EnsureCustomerMayPlaceAnother(3));
}
