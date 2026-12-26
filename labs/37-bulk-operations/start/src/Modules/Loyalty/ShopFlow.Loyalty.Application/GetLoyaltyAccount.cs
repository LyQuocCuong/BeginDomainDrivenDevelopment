using FluentValidation;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.Loyalty.Application;

public sealed record GetLoyaltyAccountQuery(Guid CustomerId) : IQuery<Result<LoyaltyAccountDto>>;

public sealed class GetLoyaltyAccountHandler(ILoyaltyReadModel accounts) : IQueryHandler<GetLoyaltyAccountQuery, Result<LoyaltyAccountDto>>
{
    public async Task<Result<LoyaltyAccountDto>> HandleAsync(GetLoyaltyAccountQuery query, CancellationToken ct = default) =>
        await accounts.FindAsync(query.CustomerId, ct) is { } account
            ? account
            : Error.NotFound("loyalty.member_not_found", $"Customer {query.CustomerId} has no loyalty account yet.");
}

public sealed class GetLoyaltyAccountQueryValidator : AbstractValidator<GetLoyaltyAccountQuery>
{
    public GetLoyaltyAccountQueryValidator() => RuleFor(q => q.CustomerId).NotEmpty();
}
