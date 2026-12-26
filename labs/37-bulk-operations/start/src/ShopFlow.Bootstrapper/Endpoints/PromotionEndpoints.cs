using ShopFlow.BuildingBlocks.Web;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Application.Promotions;

namespace ShopFlow.Bootstrapper.Endpoints;

/// <summary>Lab 36: what Marketing sends to draft a campaign.</summary>
public sealed record DraftPromotionRequest(
    string Code, decimal PercentOff, decimal SubtotalOver, string Segment, DateTimeOffset StartsAt, DateTimeOffset? EndsAt = null);

public static class PromotionEndpoints
{
    public static RouteGroupBuilder MapPromotionEndpoints(this IEndpointRouteBuilder api)
    {
        var promotions = api.MapGroup("/promotions").WithTags("Promotions");
        promotions.MapGet("/", List);
        promotions.MapPost("/", Draft);
        // Lab 36: one endpoint per DECISION of Marketing (task-based), not PUT /promotions/{code} with a status field.
        promotions.MapPost("/{code}/activate", (string code, IDispatcher d, CancellationToken ct) => Change(code, PromotionChange.Activate, d, ct));
        promotions.MapPost("/{code}/pause", (string code, IDispatcher d, CancellationToken ct) => Change(code, PromotionChange.Pause, d, ct));
        promotions.MapPost("/{code}/end", (string code, IDispatcher d, CancellationToken ct) => Change(code, PromotionChange.End, d, ct));
        promotions.MapGet("/{code}/audience", GetAudience);
        return promotions;
    }

    private static async Task<IResult> List(IDispatcher dispatcher, CancellationToken ct) =>
        TypedResults.Ok(await dispatcher.QueryAsync(new ListPromotionsQuery(), ct));

    private static async Task<IResult> Draft(DraftPromotionRequest body, IDispatcher dispatcher, CancellationToken ct)
    {
        var drafted = await dispatcher.SendAsync(new DraftPromotionCommand(
            body.Code, body.PercentOff, body.SubtotalOver, body.Segment, body.StartsAt, body.EndsAt), ct);
        return drafted.IsSuccess
            ? TypedResults.Created($"/api/v1/promotions/{drafted.Value}/audience", new { code = drafted.Value, status = "Draft" })
            : drafted.Error.ToProblem();
    }

    private static async Task<IResult> Change(string code, PromotionChange change, IDispatcher dispatcher, CancellationToken ct)
    {
        var changed = await dispatcher.SendAsync(new ChangePromotionCommand(code, change), ct);
        return changed.IsSuccess ? TypedResults.NoContent() : changed.Error.ToProblem();
    }

    /// <summary>Lab 23: how many customers a promotion targets (Marketing, before a campaign).</summary>
    private static async Task<IResult> GetAudience(string code, IDispatcher dispatcher, CancellationToken ct)
    {
        var audience = await dispatcher.QueryAsync(new GetPromotionAudienceQuery(code), ct);
        return audience.IsSuccess ? TypedResults.Ok(audience.Value) : audience.Error.ToProblem();
    }
}
