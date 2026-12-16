using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Infrastructure.Payments;
using ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

namespace ShopFlow.Api.Tests;

/// <summary>
/// Lab 20: a handful of end-to-end journeys over HTTP + PostgreSQL. Rules are NOT re-tested here (unit tests own
/// them) — these tests check that the pieces fit together on the real infrastructure.
/// </summary>
[Collection(PostgresApiCollection.Name)]
[Trait("Category", "Integration")]
public class PostgresApiTests(PostgresApi api)
{
    // Seeded by the migrations (Infrastructure DemoCustomers).
    private const string Regular = "0193f0aa-0000-7000-8000-000000000001";
    private const string Gold = "0193f0aa-0000-7000-8000-000000000002";

    private readonly HttpClient _client = api.CreateClient();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<Guid> PlaceOrder(string customerId, decimal unitPrice = 150_000m)
    {
        var response = await _client.PostAsJsonAsync("/api/v1/orders",
            new { customerId, lines = new[] { new { sku = "CASE-01", quantity = 2, unitPrice } } }, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(Ct));
        return (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
    }

    private async Task<JsonElement> GetOrder(Guid id) =>
        await _client.GetFromJsonAsync<JsonElement>($"/api/v1/orders/{id}", Ct);

    private async Task<decimal> Pay(Guid id)
    {
        var due = (await GetOrder(id)).GetProperty("amountDue").GetDecimal();
        (await _client.PostAsJsonAsync($"/api/v1/orders/{id}/payments", new { amountReceived = due }, Ct))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
        return due;
    }

    [Fact]
    public async Task The_api_under_test_really_talks_to_PostgreSQL()
    {
        await using var scope = api.Services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetService<OrderingDbContext>();

        db.ShouldNotBeNull("the API still runs on the in-memory adapters — no connection string reached it");
        db.Database.ProviderName.ShouldBe("Npgsql.EntityFrameworkCore.PostgreSQL");
        (await db.Database.GetAppliedMigrationsAsync(Ct)).ShouldNotBeEmpty();
    }

    [Fact]
    public async Task An_order_lives_its_whole_life_over_HTTP_and_PostgreSQL()
    {
        var id = await PlaceOrder(Regular);
        var paid = await Pay(id);

        (await _client.PostAsJsonAsync($"/api/v1/orders/{id}/refunds", new { amount = paid, reason = "Changed mind" }, Ct))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var order = await GetOrder(id);
        order.GetProperty("status").GetString().ShouldBe("Refunded");
        order.GetProperty("lines")[0].GetProperty("sku").GetString().ShouldBe("CASE-01");   // jsonb round-trip
    }

    [Fact]
    public async Task Listing_filters_by_customer_and_status_in_SQL()
    {
        var paid = await PlaceOrder(Gold);
        await Pay(paid);
        var unpaid = await PlaceOrder(Gold);

        var response = await _client.GetAsync($"/api/v1/orders?customerId={Gold}&status=Paid&pageSize=100", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        var ids = (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("items").EnumerateArray()
            .Select(o => o.GetProperty("id").GetGuid()).ToList();
        ids.ShouldContain(paid);
        ids.ShouldNotContain(unpaid);
    }

    [Fact]
    public async Task What_one_request_changes_on_a_customer_is_what_the_database_keeps()   // Lab 25
    {
        // A brand-new customer: placing the order (request 1) loads her, paying it (request 2) loads her AGAIN to record
        // the paid order. Anything caching the aggregate between requests hands request 2 a copy its DbContext does
        // not track → the change is silently not saved → she stays a "first-time buyer" with no points.
        var customer = Customer.Register("Mai Tester", new Email($"mai.{Guid.NewGuid():N}@example.com"));
        await using (var scope = api.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OrderingDbContext>();
            db.Customers.Add(customer);
            await db.SaveChangesAsync(Ct);
        }

        await Pay(await PlaceOrder(customer.Id.Value.ToString()));

        await using (var scope = api.Services.CreateAsyncScope())
        {
            var stored = await scope.ServiceProvider.GetRequiredService<OrderingDbContext>().Customers.AsNoTracking()
                .SingleAsync(c => c.Id == customer.Id, Ct);
            stored.PaidOrders.ShouldBe(1);
            stored.LoyaltyPoints.ShouldBeGreaterThan(0);
        }
    }

    [Fact]
    public async Task Two_simultaneous_refunds_pay_the_money_out_once()
    {
        var id = await PlaceOrder(Regular);
        var paid = await Pay(id);

        // Two staff members press "Refund everything" at the same moment (Lab 18) — this time through the whole stack.
        var responses = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ =>
            _client.PostAsJsonAsync($"/api/v1/orders/{id}/refunds", new { amount = paid, reason = "Duplicate click" }, Ct)));

        responses.Select(r => r.StatusCode).ShouldBe([HttpStatusCode.NoContent, HttpStatusCode.Conflict], ignoreOrder: true);
        api.Services.GetRequiredService<InMemoryPaymentGateway>().Refunds
            .Where(r => r.OrderId == new OrderId(id)).ShouldHaveSingleItem();
    }

    /// <summary>
    /// Lab 27: two modules, ONE PostgreSQL database, TWO schemas. The order lands in ordering."Orders"; Inventory —
    /// reacting to OrderPlacedIntegrationEvent in its own transaction — holds the stock in inventory."StockItems".
    /// Lab 28: the event travels through ordering."OutboxMessages" (same transaction as the order) and the relay;
    /// Inventory records it in inventory."InboxMessages" (same transaction as the reservation).
    /// </summary>
    [Fact]
    public async Task An_order_is_saved_by_Ordering_and_its_stock_held_by_Inventory_each_in_its_own_schema()
    {
        await OutboxDrained();   // orders of the other tests may still be on their way to Inventory
        var before = await Reserved("CASE-01");

        var orderId = await PlaceOrder(Regular);

        (await Eventually.Until(() => Reserved("CASE-01"), r => r == before + 2)).ShouldBe(before + 2);
        await using var scope = api.Services.CreateAsyncScope();
        var outbox = scope.ServiceProvider.GetRequiredService<OrderingDbContext>().OutboxMessages;
        var messages = await outbox.AsNoTracking().ToListAsync(Ct);
        messages.Where(m => m.Content.Contains(orderId.ToString())).ShouldHaveSingleItem().ProcessedAt.ShouldNotBeNull();
    }

    private async Task<int> Reserved(string sku) =>
        (await _client.GetFromJsonAsync<JsonElement>($"/api/v1/inventory/{sku}", Ct)).GetProperty("reserved").GetInt32();

    private async Task OutboxDrained()
    {
        (await Eventually.Until(async () =>
        {
            await using var scope = api.Services.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<OrderingDbContext>().OutboxMessages
                .CountAsync(m => m.ProcessedAt == null, Ct);
        }, pending => pending == 0)).ShouldBe(0);
    }
}
