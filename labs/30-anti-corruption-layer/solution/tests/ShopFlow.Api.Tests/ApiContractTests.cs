using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Infrastructure.Persistence;

namespace ShopFlow.Api.Tests;

/// <summary>Lab 19: what a client sees — status codes, headers, and the exact shape of every body.</summary>
public class ApiContractTests : IClassFixture<ShopFlowApi>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private const string Regular = "0193f0aa-0000-7000-8000-000000000001";
    private readonly HttpClient _client;

    public ApiContractTests(ShopFlowApi api) => _client = api.CreateClient();

    private Task<HttpResponseMessage> PlaceOrder(object body) => _client.PostAsJsonAsync("/api/v1/orders", body);

    private static object ValidOrder() =>
        new { customerId = Regular, lines = new[] { new { sku = "CASE-01", quantity = 2, unitPrice = 150_000 } } };

    private static async Task<JsonElement> Json(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>());

    [Fact]
    public async Task Placing_an_order_answers_201_with_the_location_of_the_new_order()
    {
        var response = await PlaceOrder(ValidOrder());

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var id = (await Json(response)).GetProperty("id").GetGuid();
        response.Headers.Location!.ToString().ShouldEndWith($"/api/v1/orders/{id}");
    }

    [Fact]
    public async Task An_order_is_exposed_as_its_DTO_and_nothing_else()
    {
        var id = (await Json(await PlaceOrder(ValidOrder()))).GetProperty("id").GetGuid();

        var order = await Json(await _client.GetAsync($"/api/v1/orders/{id}", Ct));

        // The contract, exactly: no domainEvents, no refundableAmount, no value-object wrappers ({"value": …}).
        order.EnumerateObject().Select(p => p.Name).ShouldBe(
            ["id", "customerId", "customerEmail", "status", "totalAmount", "discount", "shippingFee", "amountDue", "currency", "lines"],
            ignoreOrder: true);
        order.GetProperty("lines")[0].EnumerateObject().Select(p => p.Name).ShouldBe(["sku", "quantity", "unitPrice"], ignoreOrder: true);
        order.GetProperty("customerEmail").ValueKind.ShouldBe(JsonValueKind.String);
    }

    [Fact]
    public async Task Invalid_input_is_a_400_validation_problem_with_every_field_error()
    {
        var response = await PlaceOrder(new { customerId = Regular, lines = new[] { new { sku = "bad sku", quantity = 0, unitPrice = 1 } } });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        var problem = await Json(response);
        problem.GetProperty("code").GetString().ShouldBe("validation.failed");
        problem.GetProperty("type").GetString().ShouldBe("https://docs.shopflow.example/errors/validation.failed");
        problem.GetProperty("status").GetInt32().ShouldBe(400);
        var errors = problem.GetProperty("errors");
        errors.TryGetProperty("Lines[0].Sku", out _).ShouldBeTrue();
        errors.TryGetProperty("Lines[0].Quantity", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task A_business_refusal_is_a_problem_with_a_stable_code_never_a_500()
    {
        var response = await PlaceOrder(new { customerId = "0193f0aa-0000-7000-8000-0000000000ff",
            lines = new[] { new { sku = "CASE-01", quantity = 1, unitPrice = 150_000 } } });

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        var problem = await Json(response);
        problem.GetProperty("code").GetString().ShouldBe("customer.not_found");
        problem.GetProperty("title").GetString().ShouldBe("The resource was not found.");
    }

    [Fact]
    public async Task An_unknown_order_is_a_404_problem()
    {
        var response = await _client.GetAsync($"/api/v1/orders/{Guid.CreateVersion7()}", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        (await Json(response)).GetProperty("code").GetString().ShouldBe("order.not_found");
    }

    [Fact]
    public async Task A_conflict_is_a_409_problem()
    {
        var id = (await Json(await PlaceOrder(ValidOrder()))).GetProperty("id").GetGuid();

        var response = await _client.PostAsJsonAsync($"/api/v1/orders/{id}/refunds", new { amount = 1000, reason = "not paid yet" }, cancellationToken: Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        (await Json(response)).GetProperty("code").GetString().ShouldBe("order.not_refundable");
    }

    [Fact]
    public async Task An_unknown_carrier_is_a_400_problem()   // Lab 22: the strategy factory refuses, nothing throws
    {
        var response = await _client.PostAsJsonAsync($"/api/v1/customers/{DemoCustomers.Regular.Value}/checkout", new { carrier = "pigeon" }, cancellationToken: Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        (await Json(response)).GetProperty("code").GetString().ShouldBe("shipping.unknown_carrier");
    }

    [Fact]
    public async Task The_new_couponCodes_field_is_part_of_the_v1_contract()   // Lab 24: added, not breaking
    {
        var response = await _client.PostAsJsonAsync($"/api/v1/customers/{DemoCustomers.Regular.Value}/checkout",
            new { couponCodes = new[] { "A", "B", "C", "D", "E", "F" } }, cancellationToken: Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);   // bound and validated — not silently ignored
        (await Json(response)).GetProperty("errors").GetProperty("CouponCodes").GetArrayLength().ShouldBe(1);
    }

    [Fact]
    public async Task Malformed_json_is_a_400_problem()
    {
        var response = await _client.PostAsync("/api/v1/orders",
            new StringContent("{ \"customerId\": ", System.Text.Encoding.UTF8, "application/json"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task An_unknown_route_is_a_404_problem_too()
    {
        var response = await _client.GetAsync("/api/v1/nothing-here", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task The_old_unversioned_routes_are_gone()
    {
        (await _client.GetAsync("/orders", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}

/// <summary>A crash must be logged on the server and told to the client without a single internal detail.</summary>
public class UnexpectedErrorTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class BrokenReadModel : IOrderReadModel
    {
        public Task<OrderDto?> GetByIdAsync(Guid orderId, CancellationToken ct = default) =>
            throw new InvalidOperationException("Npgsql: password authentication failed for user 'shopflow' at db-prod-01:5432");

        public Task<PagedResult<OrderSummaryDto>> ListAsync(Guid? customerId, ShopFlow.Ordering.Domain.Orders.OrderStatus? status,
            int page, int pageSize, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<Guid>> AwaitingPaymentPlacedBeforeAsync(DateTimeOffset placedBefore, int max,
            CancellationToken ct = default) => throw new NotSupportedException();
    }

    [Fact]
    public async Task A_crash_is_a_500_problem_that_leaks_nothing()
    {
        await using var factory = new ShopFlowApi();
        await using var api = factory.WithWebHostBuilder(web =>
            web.ConfigureServices(services => services.AddSingleton<IOrderReadModel, BrokenReadModel>()));

        var response = await api.CreateClient().GetAsync($"/api/v1/orders/{Guid.CreateVersion7()}", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        var body = await response.Content.ReadAsStringAsync(Ct);
        body.ShouldNotContain("password");
        body.ShouldNotContain("db-prod-01");
        body.ShouldNotContain("InvalidOperationException");
        var problem = JsonDocument.Parse(body).RootElement;
        problem.GetProperty("code").GetString().ShouldBe("internal");
        problem.TryGetProperty("traceId", out _).ShouldBeTrue();
    }
}
