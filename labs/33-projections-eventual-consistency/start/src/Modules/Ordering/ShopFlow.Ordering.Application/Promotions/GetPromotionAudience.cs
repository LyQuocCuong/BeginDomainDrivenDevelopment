using FluentValidation;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Orders.Promotions;

namespace ShopFlow.Ordering.Application.Promotions;

/// <summary>How many customers a running promotion targets — Marketing checks it before announcing a campaign.</summary>
/// <param name="Rule">The audience in words, straight from the specification: "(VIP member OR first-time buyer)".</param>
public sealed record PromotionAudienceDto(string Code, string Rule, int Customers);

public sealed record GetPromotionAudienceQuery(string Code) : IQuery<Result<PromotionAudienceDto>>;

/// <summary>
/// The SAME audience specification that PricingService checks at checkout runs here as SQL — the rule cannot drift
/// between "who we announce the campaign to" and "who actually gets the discount".
/// </summary>
public sealed class GetPromotionAudienceHandler(ICustomerReadModel customers)
    : IQueryHandler<GetPromotionAudienceQuery, Result<PromotionAudienceDto>>
{
    public async Task<Result<PromotionAudienceDto>> HandleAsync(GetPromotionAudienceQuery query, CancellationToken ct = default)
    {
        var promotion = PromotionCatalog.Find(query.Code);
        if (promotion is null) return PromotionErrors.NotFound(query.Code);

        var count = await customers.CountAsync(promotion.Audience, ct);
        return new PromotionAudienceDto(promotion.Code, promotion.Audience.Description, count);
    }
}

public sealed class GetPromotionAudienceQueryValidator : AbstractValidator<GetPromotionAudienceQuery>
{
    public GetPromotionAudienceQueryValidator() => RuleFor(q => q.Code).NotEmpty().MaximumLength(30);
}
