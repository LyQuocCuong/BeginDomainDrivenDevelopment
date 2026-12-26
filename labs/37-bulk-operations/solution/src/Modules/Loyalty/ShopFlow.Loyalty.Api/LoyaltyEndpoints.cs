using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Web;
using ShopFlow.Loyalty.Application;

namespace ShopFlow.Loyalty.Api;

public static class LoyaltyEndpoints
{
    public static RouteGroupBuilder MapLoyaltyEndpoints(this IEndpointRouteBuilder api)
    {
        var loyalty = api.MapGroup("/loyalty").WithTags("Loyalty");
        loyalty.MapGet("/members/{customerId:guid}", GetMember);
        return loyalty;
    }

    /// <summary>Balance, tier, how far to the next tier, and the history ("why do I have these points?").</summary>
    private static async Task<IResult> GetMember(Guid customerId, IDispatcher dispatcher, CancellationToken ct)
    {
        var account = await dispatcher.QueryAsync(new GetLoyaltyAccountQuery(customerId), ct);
        return account.IsSuccess ? TypedResults.Ok(account.Value) : account.Error.ToProblem();
    }
}
