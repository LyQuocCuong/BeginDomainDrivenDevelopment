using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Application.Abstractions;
using ShopFlow.Application.Ordering;
using ShopFlow.Application.Tests.TestSupport;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.SharedKernel;
using ShopFlow.Infrastructure;

namespace ShopFlow.Application.Tests.Ordering;

public class ListOrdersTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly ServiceProvider _services = new ServiceCollection().AddApplication().AddInfrastructure().BuildServiceProvider();

    private IDispatcher Dispatcher => _services.GetRequiredService<IDispatcher>();

    [Fact]
    public async Task Lists_a_customer_s_orders_through_the_read_model()
    {
        var customer = CustomerId.New();
        for (var i = 0; i < 3; i++)
        {
            var order = Order.StartCheckout(customer, new Email("an@example.com"));
            order.AddLine(new Sku("CASE-01"), new Quantity(1), Money.Vnd(150_000m)).ShouldSucceed();
            order.Place().ShouldSucceed();
            await _services.GetRequiredService<IOrderRepository>().AddAsync(order, Ct);
        }

        var page = (await Dispatcher.QueryAsync(new ListOrdersQuery(customer.Value, "awaitingpayment", 1, 2), Ct)).ShouldSucceed();

        page.TotalCount.ShouldBe(3);
        page.Items.Count.ShouldBe(2);
    }

    [Theory]
    [InlineData(0, 20, null)]
    [InlineData(1, 0, null)]
    [InlineData(1, 100_000, null)]
    [InlineData(1, 20, "Shipped-ish")]
    public async Task A_bad_page_or_status_is_refused_before_the_database(int page, int pageSize, string? status) =>
        (await Dispatcher.QueryAsync(new ListOrdersQuery(null, status, page, pageSize), Ct))
            .ShouldFailWith("validation.failed");
}
