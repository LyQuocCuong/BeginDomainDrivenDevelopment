using ShopFlow.Bootstrapper.Contracts;
using ShopFlow.BuildingBlocks.Web;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Application.Orders.Marketplace;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Bootstrapper.Endpoints;

/// <summary>
/// Lab 19 — the presentation layer stays THIN: translate HTTP ⇄ use case, nothing else. No repository, no aggregate,
/// no business rule here (an architecture test checks it). Every response body is a DTO or a Problem Details.
/// </summary>
public static class OrderEndpoints
{
    public static RouteGroupBuilder MapOrderEndpoints(this IEndpointRouteBuilder api)
    {
        var orders = api.MapGroup("/orders").WithTags("Orders");

        orders.MapPost("/", PlaceOrder);
        orders.MapGet("/", ListOrders);
        orders.MapGet("/{id:guid}", GetOrder).WithName(GetOrderRoute);
        orders.MapPost("/{id:guid}/payments", ConfirmPayment);
        orders.MapPost("/{id:guid}/cancel", Cancel);   // Lab 26: back office — the agent says who they are and why
        orders.MapPost("/cancel-overdue", CancelOverdue);   // Lab 26: called by the scheduler (a hosted job comes in Lab 28)
        orders.MapPost("/{id:guid}/refunds", Refund);
        orders.MapPost("/imports", ReceiveImport);                    // Lab 37: a marketplace's file
        orders.MapPost("/imports/{importId:guid}/process", ProcessImport);
        orders.MapGet("/imports/{importId:guid}", GetImport);
        orders.MapPost("/archive", Archive);                          // Lab 37: called by the scheduler
        return orders;
    }

    public const string GetOrderRoute = "GetOrder";

    private static async Task<IResult> PlaceOrder(PlaceOrderRequest body, IDispatcher dispatcher, CancellationToken ct)
    {
        var command = new PlaceOrderCommand(body.CustomerId,
            (body.Lines ?? []).Select(l => new PlaceOrderLine(l.Sku, l.Quantity, l.UnitPrice)).ToList(), body.CouponCode);

        var placed = await dispatcher.SendAsync(command, ct);
        return placed.IsSuccess ? Created(placed.Value) : placed.Error.ToProblem();
    }

    private static async Task<IResult> ListOrders(Guid? customerId, string? status, int? page, int? pageSize,
        IDispatcher dispatcher, CancellationToken ct)
    {
        var listed = await dispatcher.QueryAsync(new ListOrdersQuery(customerId, status, page ?? 1, pageSize ?? 20), ct);
        return listed.IsSuccess ? TypedResults.Ok(listed.Value) : listed.Error.ToProblem();
    }

    private static async Task<IResult> GetOrder(Guid id, IDispatcher dispatcher, CancellationToken ct) =>
        await dispatcher.QueryAsync(new GetOrderByIdQuery(id), ct) is { } order
            ? TypedResults.Ok(order)
            : OrderErrors.NotFound.ToProblem();

    private static async Task<IResult> ConfirmPayment(Guid id, ConfirmPaymentRequest body, IDispatcher dispatcher, CancellationToken ct)
    {
        var paid = await dispatcher.SendAsync(new ConfirmPaymentCommand(id, body.AmountReceived), ct);
        return paid.IsSuccess ? TypedResults.NoContent() : paid.Error.ToProblem();
    }

    private static async Task<IResult> Cancel(Guid id, SupportCancelRequest? body, IDispatcher dispatcher, CancellationToken ct)
    {
        var cancelled = await dispatcher.SendAsync(new CancelOrderCommand(id, AgentId: body?.AgentId, Reason: body?.Reason), ct);
        return cancelled.IsSuccess ? TypedResults.NoContent() : cancelled.Error.ToProblem();
    }

    private static async Task<IResult> CancelOverdue(int? max, IDispatcher dispatcher, CancellationToken ct) =>
        TypedResults.Ok(await dispatcher.SendAsync(new CancelOverdueOrdersCommand(max ?? 100), ct));

    /// <summary>202: the file is safe with us; the orders are made by /process — and GET says how far that is.</summary>
    private static async Task<IResult> ReceiveImport(MarketplaceFileRequest body, IDispatcher dispatcher, CancellationToken ct)
    {
        var received = await dispatcher.SendAsync(new ReceiveMarketplaceFileCommand(body.Marketplace, body.CustomerId,
            (body.Orders ?? []).Select(o => new MarketplaceOrderRow(o.OrderNo, o.BuyerEmail,
                (o.Lines ?? []).Select(l => new PlaceOrderLine(l.Sku, l.Quantity, l.UnitPrice)).ToList())).ToList()), ct);
        return received.IsSuccess
            ? TypedResults.Accepted($"/api/v1/orders/imports/{received.Value}", new CreatedResponse(received.Value))
            : received.Error.ToProblem();
    }

    private static async Task<IResult> ProcessImport(Guid importId, IDispatcher dispatcher, CancellationToken ct)
    {
        var processed = await dispatcher.SendAsync(new ProcessMarketplaceImportCommand(importId), ct);
        return processed.IsSuccess ? TypedResults.Ok(processed.Value) : processed.Error.ToProblem();
    }

    private static async Task<IResult> GetImport(Guid importId, IDispatcher dispatcher, CancellationToken ct) =>
        await dispatcher.QueryAsync(new GetMarketplaceImportQuery(importId), ct) is { } report
            ? TypedResults.Ok(report)
            : MarketplaceImportErrors.NotFound.ToProblem();

    private static async Task<IResult> Archive(IDispatcher dispatcher, CancellationToken ct) =>
        TypedResults.Ok(await dispatcher.SendAsync(new ArchiveClosedOrdersCommand(), ct));

    private static async Task<IResult> Refund(Guid id, RefundRequest body, IDispatcher dispatcher, CancellationToken ct)
    {
        var refunded = await dispatcher.SendAsync(new RefundOrderCommand(id, body.Amount, body.Reason), ct);
        return refunded.IsSuccess ? TypedResults.NoContent() : refunded.Error.ToProblem();
    }

    /// <summary>201 + Location of the new order, built from the route name (no hand-written URL to drift).</summary>
    internal static IResult Created(Guid id) =>
        TypedResults.CreatedAtRoute(new CreatedResponse(id), GetOrderRoute, new { id });
}
