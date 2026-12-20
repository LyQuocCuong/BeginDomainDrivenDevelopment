using FluentValidation;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Orders.Promotions;

namespace ShopFlow.Ordering.Application.Promotions;

/// <summary>How many customers a promotion targets — Marketing checks it before announcing a campaign.</summary>
/// <param name="Rule">The audience in words, straight from the specification: "(VIP member OR first-time buyer)".</param>
public sealed record PromotionAudienceDto(string Code, string Rule, int Customers);

public sealed record GetPromotionAudienceQuery(string Code) : IQuery<Result<PromotionAudienceDto>>;

/// <summary>
/// The SAME audience specification that PricingService checks at checkout runs here as SQL — the rule cannot drift
/// between "who we announce the campaign to" and "who actually gets the discount".
/// Lab 36: the promotion comes from the store; its segment NAME gives back the specification.
/// </summary>
public sealed class GetPromotionAudienceHandler(IPromotionReadModel promotions, ICustomerReadModel customers)
    : IQueryHandler<GetPromotionAudienceQuery, Result<PromotionAudienceDto>>
{
    public async Task<Result<PromotionAudienceDto>> HandleAsync(GetPromotionAudienceQuery query, CancellationToken ct = default)
    {
        var promotion = await promotions.FindAsync(query.Code, ct);
        if (promotion is null) return PromotionErrors.NotFound(query.Code);

        var audience = PromotionSegment.FromName(promotion.Segment).Rule;
        var count = await customers.CountAsync(audience, ct);
        return new PromotionAudienceDto(promotion.Code, audience.Description, count);
    }
}

public sealed class GetPromotionAudienceQueryValidator : AbstractValidator<GetPromotionAudienceQuery>
{
    public GetPromotionAudienceQueryValidator() => RuleFor(q => q.Code).NotEmpty().MaximumLength(30);
}

public sealed record ListPromotionsQuery : IQuery<IReadOnlyList<PromotionDto>>;

public sealed class ListPromotionsHandler(IPromotionReadModel promotions) : IQueryHandler<ListPromotionsQuery, IReadOnlyList<PromotionDto>>
{
    public Task<IReadOnlyList<PromotionDto>> HandleAsync(ListPromotionsQuery query, CancellationToken ct = default) =>
        promotions.ListAsync(ct);
}
