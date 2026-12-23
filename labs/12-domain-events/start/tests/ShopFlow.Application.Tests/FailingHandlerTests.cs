using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.Application.Common;
using ShopFlow.Application.Notifications;
using ShopFlow.Application.Ordering;
using ShopFlow.Domain.Carts;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.SharedKernel;
using ShopFlow.Infrastructure;

namespace ShopFlow.Application.Tests;

/// <summary>
/// One event, several handlers: what happens when ONE of them fails? These tests describe what our simple dispatcher
/// does TODAY (one after the other, stop at the first error). They are not the behaviour every system wants — see
/// "Một event, nhiều handler" and Break &amp; Fix scenario 2 in the README.
/// </summary>
public class FailingHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly SmtpServer _smtp = new() { IsDown = true };

    private ServiceProvider Shop(Action<IServiceCollection>? customize = null)
    {
        var services = new ServiceCollection()
            .AddApplication()
            .AddInfrastructure()
            .AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)))
            .AddSingleton<IEmailSender>(_smtp);   // the last registration wins
        customize?.Invoke(services);
        return services.BuildServiceProvider();
    }

    private static async Task<Customer> CustomerWithCart(IServiceProvider shop)
    {
        var customer = Customer.Register("Tran Linh", new Email("linh@example.com"));
        await shop.GetRequiredService<ICustomerRepository>().AddAsync(customer, Ct);
        var cart = Cart.StartFor(customer.Id);
        cart.AddItem(new Sku("APP-PRO2"), new Quantity(1));
        await shop.GetRequiredService<ICartRepository>().AddAsync(cart, Ct);
        return customer;
    }

    private static Task<Guid> Checkout(IServiceProvider shop, Customer customer) =>
        shop.GetRequiredService<CheckoutCartHandler>().HandleAsync(new CheckoutCartCommand(customer.Id.Value), Ct);

    /// <summary>The request fails BECAUSE OF the e-mail handler (whatever exception the dispatcher reports).</summary>
    private async Task CheckoutFails(IServiceProvider shop, Customer customer)
    {
        await Should.ThrowAsync<Exception>(() => Checkout(shop, customer));
        _smtp.Attempts.ShouldBe(1);
    }

    private static Task<int> OrdersOf(IServiceProvider shop, Customer customer) =>
        shop.GetRequiredService<IOrderRepository>().CountAwaitingPaymentAsync(customer.Id, Ct);

    private static async Task<bool> CartIsEmpty(IServiceProvider shop, Customer customer) =>
        (await shop.GetRequiredService<ICartRepository>().GetForCustomerAsync(customer.Id, Ct))!.IsEmpty;

    [Fact]
    public async Task A_failing_handler_stops_the_next_ones_although_the_order_is_already_saved()
    {
        await using var shop = Shop();
        var customer = await CustomerWithCart(shop);

        await CheckoutFails(shop, customer);                        // the customer sees an error…

        (await OrdersOf(shop, customer)).ShouldBe(1);               // …but the order exists,
        (await CartIsEmpty(shop, customer)).ShouldBeFalse();        // …and ClearCartWhenOrderPlaced never ran
    }

    [Fact]
    public async Task So_a_customer_who_tries_again_orders_twice()
    {
        await using var shop = Shop();
        var customer = await CustomerWithCart(shop);
        await CheckoutFails(shop, customer);

        _smtp.IsDown = false;
        await Checkout(shop, customer);   // "it said error, let me click again"

        (await OrdersOf(shop, customer)).ShouldBe(2);
    }

    [Fact]
    public async Task Which_handlers_ran_before_the_failure_depends_on_the_registration_order()
    {
        // Same handlers, same failure: only the order of two lines in DependencyInjection.cs changed.
        await using var shop = Shop(services =>
        {
            var mail = services.Single(s => s.ImplementationType == typeof(SendOrderConfirmationWhenOrderPlaced));
            services.Remove(mail);
            services.Add(mail);   // now registered AFTER ClearCartWhenOrderPlaced
        });
        var customer = await CustomerWithCart(shop);

        await CheckoutFails(shop, customer);

        (await CartIsEmpty(shop, customer)).ShouldBeTrue();
    }

    private sealed class SmtpServer : IEmailSender
    {
        public bool IsDown { get; set; }
        public int Attempts { get; private set; }

        public async Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
        {
            await Task.Yield();
            Attempts++;
            if (IsDown) throw new IOException("SMTP server is down");
        }
    }
}
