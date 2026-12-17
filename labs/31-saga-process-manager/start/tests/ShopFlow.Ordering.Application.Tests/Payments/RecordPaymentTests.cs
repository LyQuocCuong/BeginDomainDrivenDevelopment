using Microsoft.Extensions.DependencyInjection;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Catalog;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Ordering.Application.Payments;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Infrastructure;
using ShopFlow.Ordering.Infrastructure.Payments;
using static ShopFlow.Ordering.Application.Tests.Payments.ProviderMessages;

namespace ShopFlow.Ordering.Application.Tests.Payments;

/// <summary>
/// Lab 30 — the whole inbound path without HTTP: provider fields → ACL → <see cref="RecordPaymentCommand"/> → order.
/// The use case is the same for both providers; only their channel (ACL facade) differs.
/// </summary>
public class RecordPaymentTests : IAsyncDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly ServiceProvider _services = new ServiceCollection()
        .AddOrderingModule(payments: new PaymentProviderOptions(ProviderMessages.SaoPay, ProviderMessages.ViXanh))
        .AddCatalogModule().AddInventoryModule()
        .BuildServiceProvider();

    private async Task<Order> AnOrderAwaitingPayment()
    {
        var order = OrderBuilder.AnOrder().WithLine("CASE-01", 1, 150_000m).Placed().Build();
        await _services.GetRequiredService<IOrderRepository>().AddAsync(order, Ct);
        return order;
    }

    /// <summary>What the notification endpoint does: read through the provider's channel, record, acknowledge.</summary>
    private async Task<(Result Outcome, object Ack)> Notify(string provider, IReadOnlyDictionary<string, string> fields)
    {
        await using var scope = _services.CreateAsyncScope();
        var channel = scope.ServiceProvider.GetServices<IPaymentNotificationChannel>().Single(c => c.Provider == provider);
        var read = channel.Read(fields);
        var outcome = read.IsSuccess
            ? await scope.ServiceProvider.GetRequiredService<IDispatcher>().SendAsync(new RecordPaymentCommand(read.Value), Ct)
            : Result.Failure(read.Error);
        return (outcome, channel.Acknowledge(outcome));
    }

    private async Task<OrderStatus> StatusOf(Order order) =>
        (await _services.GetRequiredService<IOrderRepository>().GetAsync(order.Id, Ct))!.Status;

    [Fact]
    public async Task A_successful_SaoPay_payment_confirms_the_order()
    {
        var order = await AnOrderAwaitingPayment();

        var (outcome, ack) = await Notify("saopay", SaoPayIpn(order.Id, "15000000"));

        outcome.ShouldSucceed();
        ack.ShouldBe(new Infrastructure.Payments.SaoPay.SaoPayAcknowledgement("00", "Confirm Success"));
        (await StatusOf(order)).ShouldBe(OrderStatus.Paid);
    }

    [Fact]
    public async Task A_successful_VíXanh_payment_confirms_the_order_through_the_same_use_case()
    {
        var order = await AnOrderAwaitingPayment();

        (await Notify("vixanh", ViXanhWebhook(order.Id, "150000"))).Outcome.ShouldSucceed();

        (await StatusOf(order)).ShouldBe(OrderStatus.Paid);
    }

    [Fact]
    public async Task A_declined_payment_leaves_the_order_waiting_for_another_try()
    {
        var order = await AnOrderAwaitingPayment();

        (await Notify("saopay", SaoPayIpn(order.Id, "15000000", "51"))).Outcome.ShouldSucceed();   // acknowledged…

        (await StatusOf(order)).ShouldBe(OrderStatus.AwaitingPayment);                                // …nothing paid
    }

    [Fact]
    public async Task The_same_notification_sent_twice_pays_the_order_once()
    {
        var order = await AnOrderAwaitingPayment();
        var ipn = SaoPayIpn(order.Id, "15000000");

        await Notify("saopay", ipn);
        var (again, ack) = await Notify("saopay", ipn);   // SaoPay did not get our answer in time and re-sent it

        again.ShouldSucceed();
        ack.ShouldBeOfType<Infrastructure.Payments.SaoPay.SaoPayAcknowledgement>().RspCode.ShouldBe("00");   // stop re-sending
        (await StatusOf(order)).ShouldBe(OrderStatus.Paid);
    }

    [Fact]
    public async Task A_payment_of_the_wrong_amount_does_not_pay_the_order()
    {
        var order = await AnOrderAwaitingPayment();

        var (outcome, ack) = await Notify("saopay", SaoPayIpn(order.Id, "150000"));   // 1 500 ₫ — someone forgot the x100

        outcome.ShouldFailWith("order.amount_mismatch");
        ack.ShouldBeOfType<Infrastructure.Payments.SaoPay.SaoPayAcknowledgement>().RspCode.ShouldBe("04");
        (await StatusOf(order)).ShouldBe(OrderStatus.AwaitingPayment);
    }

    [Fact]
    public async Task A_forged_notification_never_reaches_the_order()
    {
        var order = await AnOrderAwaitingPayment();

        var (outcome, _) = await Notify("saopay", SaoPayIpn(order.Id, "15000000", secret: "guessed-secret"));

        outcome.ShouldFailWith("payment.invalid_signature");
        (await StatusOf(order)).ShouldBe(OrderStatus.AwaitingPayment);
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();
}
