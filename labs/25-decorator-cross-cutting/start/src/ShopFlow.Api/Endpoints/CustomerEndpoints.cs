using ShopFlow.Api.Contracts;
using ShopFlow.Api.Errors;
using ShopFlow.Application.Abstractions;
using ShopFlow.Application.Ordering;

namespace ShopFlow.Api.Endpoints;

public static class CustomerEndpoints
{
    public static RouteGroupBuilder MapCustomerEndpoints(this IEndpointRouteBuilder api)
    {
        var customers = api.MapGroup("/customers").WithTags("Customers");
        customers.MapPost("/{customerId:guid}/checkout", Checkout);
        return customers;
    }

    private static async Task<IResult> Checkout(Guid customerId, CheckoutRequest? body, IDispatcher dispatcher, CancellationToken ct)
    {
        var placed = await dispatcher.SendAsync(new CheckoutCartCommand(customerId, body?.CouponCode, body?.Carrier, body?.Zone, body?.CouponCodes), ct);
        return placed.IsSuccess ? OrderEndpoints.Created(placed.Value) : placed.Error.ToProblem();
    }
}
