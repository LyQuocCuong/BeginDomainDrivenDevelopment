using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Catalog;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Application.Tests.TestSupport;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Infrastructure;

namespace ShopFlow.Ordering.Application.Tests.Orders;

public class ListOrdersTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly ServiceProvider _services = new ServiceCollection().AddOrderingApplication().AddOrderingInfrastructure().AddCatalogModule().AddInventoryModule().BuildServiceProvider();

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
