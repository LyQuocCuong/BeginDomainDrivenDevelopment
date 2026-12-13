using ShopFlow.Api.Errors;
using ShopFlow.Application.Abstractions;
using ShopFlow.Application.Promotions;

namespace ShopFlow.Api.Endpoints;

public static class PromotionEndpoints
{
    public static RouteGroupBuilder MapPromotionEndpoints(this IEndpointRouteBuilder api)
    {
        var promotions = api.MapGroup("/promotions").WithTags("Promotions");
        promotions.MapGet("/{code}/audience", GetAudience);
        return promotions;
    }

    /// <summary>Lab 23: how many customers a running promotion targets (Marketing, before a campaign).</summary>
    private static async Task<IResult> GetAudience(string code, IDispatcher dispatcher, CancellationToken ct)
    {
        var audience = await dispatcher.QueryAsync(new GetPromotionAudienceQuery(code), ct);
        return audience.IsSuccess ? TypedResults.Ok(audience.Value) : audience.Error.ToProblem();
    }
}
