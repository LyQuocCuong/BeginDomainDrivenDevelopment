using Microsoft.Extensions.Time.Testing;
using ShopFlow.Ordering.Application.Payments;
using ShopFlow.Ordering.Application.Tests.TestSupport;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Infrastructure.Payments;

namespace ShopFlow.Ordering.Application.Tests.CrossCutting;

/// <summary>Lab 25: retry and logging as DECORATORS of the payment port — each tested alone, with the fake provider.</summary>
public class PaymentGatewayDecoratorTests
{
    private readonly InMemoryPaymentGateway _provider = new();
    private static readonly OrderId Order = OrderId.New();
    private static readonly Money Amount = Money.Vnd(1_000_000m);

    private RetryingPaymentGateway Retrying(IPaymentGateway inner) =>
        new(inner, PaymentRetryOptions.Immediate(retries: 2), TimeProvider.System);

    [Fact]
    public async Task A_short_outage_is_retried_and_the_customer_is_refunded_once()
    {
        _provider.BeUnavailableFor(2);

        await Retrying(_provider).RefundAsync(Order, Amount, "scratched box", TestContext.Current.CancellationToken);

        _provider.Calls.ShouldBe(3);
        _provider.Refunds.ShouldHaveSingleItem().Amount.ShouldBe(Amount);
    }

    [Fact]
    public async Task A_longer_outage_gives_up_after_three_attempts_and_says_so()
    {
        _provider.BeUnavailableFor(5);

        await Should.ThrowAsync<PaymentGatewayUnavailableException>(() =>
            Retrying(_provider).RefundAsync(Order, Amount, "scratched box", TestContext.Current.CancellationToken));

        _provider.Calls.ShouldBe(3);
        _provider.Refunds.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_timeout_is_not_retried_the_refund_may_already_have_gone_through()
    {
        _provider.TimeOutAfterPayingNext();

        var failure = await Record.ExceptionAsync(() =>
            Retrying(_provider).RefundAsync(Order, Amount, "scratched box", TestContext.Current.CancellationToken));

        _provider.Refunds.Count.ShouldBe(1, "retrying a timeout refunds the customer TWICE");
        failure.ShouldBeOfType<TimeoutException>();   // the caller must find out: someone has to check with the provider
    }

    [Fact]
    public async Task Retries_wait_as_configured_on_the_injected_clock()
    {
        var clock = new FakeTimeProvider();
        _provider.BeUnavailableFor(1);
        var gateway = new RetryingPaymentGateway(_provider, new PaymentRetryOptions([TimeSpan.FromSeconds(5)]), clock);

        var refund = gateway.RefundAsync(Order, Amount, "scratched box", TestContext.Current.CancellationToken);
        clock.Advance(TimeSpan.FromSeconds(4));
        refund.IsCompleted.ShouldBeFalse();
        clock.Advance(TimeSpan.FromSeconds(1));
        await refund;

        _provider.Refunds.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task The_logging_decorator_records_the_failure_but_never_changes_the_outcome()
    {
        var sink = new LogSink();
        _provider.BeUnavailableFor(1);
        var gateway = new LoggingPaymentGateway(_provider, new ListLogger<LoggingPaymentGateway>(sink));

        await Should.ThrowAsync<PaymentGatewayUnavailableException>(() =>
            gateway.RefundAsync(Order, Amount, "scratched box", TestContext.Current.CancellationToken));

        sink.Entries.ShouldHaveSingleItem().Message.ShouldContain("failed");
    }
}
