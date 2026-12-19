using ShopFlow.Bootstrapper.Contracts;
using ShopFlow.Bootstrapper.Errors;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Application.Orders;

namespace ShopFlow.Bootstrapper.Endpoints;

public static class CustomerEndpoints
{
    public static RouteGroupBuilder MapCustomerEndpoints(this IEndpointRouteBuilder api)
    {
        var customers = api.MapGroup("/customers").WithTags("Customers");
        customers.MapPost("/{customerId:guid}/checkout", Checkout);
        customers.MapPost("/{customerId:guid}/orders/{orderId:guid}/cancel", CancelOwnOrder);   // Lab 26
        return customers;
    }

    private static async Task<IResult> CancelOwnOrder(Guid customerId, Guid orderId, CustomerCancelRequest? body,
        IDispatcher dispatcher, CancellationToken ct)
    {
        var cancelled = await dispatcher.SendAsync(new CancelOrderCommand(orderId, CustomerId: customerId, Reason: body?.Reason), ct);
        return cancelled.IsSuccess ? TypedResults.NoContent() : cancelled.Error.ToProblem();
    }

    private static async Task<IResult> Checkout(Guid customerId, CheckoutRequest? body, IDispatcher dispatcher, CancellationToken ct)
    {
        var placed = await dispatcher.SendAsync(new CheckoutCartCommand(customerId, body?.CouponCode, body?.Carrier, body?.Zone, body?.CouponCodes), ct);
        return placed.IsSuccess ? OrderEndpoints.Created(placed.Value) : placed.Error.ToProblem();
    }
}
