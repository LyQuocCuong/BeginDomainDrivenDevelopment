using FluentValidation;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Application.Abstractions;
using ShopFlow.Ordering.Domain.Orders.Promotions;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Application.Promotions;

// Lab 36 — Marketing runs its campaigns itself (SF-3602): draft, activate, pause, end. Each use case loads the aggregate,
// lets it decide, saves. No "UpdatePromotion(everything)" endpoint: a CRUD update would let a caller jump from Ended
// back to Active by sending a status field — the lifecycle rules would live in the client.

public sealed record DraftPromotionCommand(
    string Code, decimal PercentOff, decimal SubtotalOver, string Segment, DateTimeOffset StartsAt, DateTimeOffset? EndsAt = null)
    : ICommand<Result<string>>;

public sealed class DraftPromotionHandler(IPromotionRepository promotions, IUnitOfWork unitOfWork)
    : ICommandHandler<DraftPromotionCommand, Result<string>>
{
    public async Task<Result<string>> HandleAsync(DraftPromotionCommand command, CancellationToken ct = default)
    {
        if (await promotions.FindAsync(command.Code, ct) is not null) return PromotionErrors.CodeTaken(command.Code.Trim().ToUpperInvariant());

        var promotion = Promotion.Draft(command.Code, command.PercentOff, Money.Vnd(command.SubtotalOver),
            PromotionSegment.FromName(command.Segment), command.StartsAt, command.EndsAt);
        await promotions.AddAsync(promotion, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return promotion.Code;
    }
}

public sealed class DraftPromotionCommandValidator : AbstractValidator<DraftPromotionCommand>
{
    public DraftPromotionCommandValidator()
    {
        RuleFor(c => c.Code).NotEmpty().MaximumLength(30).Matches("^[A-Za-z0-9-]+$");
        RuleFor(c => c.PercentOff).InclusiveBetween(1m, 50m);
        RuleFor(c => c.SubtotalOver).GreaterThanOrEqualTo(0m);
        RuleFor(c => c.Segment).Must(name => PromotionSegment.TryFromName(name, out _))
            .WithMessage($"Segment must be one of: {string.Join(", ", PromotionSegment.All)}.");
        RuleFor(c => c.EndsAt).GreaterThan(c => c.StartsAt).When(c => c.EndsAt is not null);
    }
}

public enum PromotionChange { Activate, Pause, End }

public sealed record ChangePromotionCommand(string Code, PromotionChange Change) : ICommand<Result>;

public sealed class ChangePromotionHandler(IPromotionRepository promotions, TimeProvider clock, IUnitOfWork unitOfWork)
    : ICommandHandler<ChangePromotionCommand, Result>
{
    public async Task<Result> HandleAsync(ChangePromotionCommand command, CancellationToken ct = default)
    {
        var promotion = await promotions.FindAsync(command.Code, ct);
        if (promotion is null) return PromotionErrors.NotFound(command.Code);

        var changed = command.Change switch
        {
            PromotionChange.Activate => promotion.Activate(clock.GetUtcNow()),
            PromotionChange.Pause => promotion.Pause(),
            _ => promotion.End(),
        };
        if (changed.IsFailure) return changed;

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}

public sealed class ChangePromotionCommandValidator : AbstractValidator<ChangePromotionCommand>
{
    public ChangePromotionCommandValidator()
    {
        RuleFor(c => c.Code).NotEmpty().MaximumLength(30);
        RuleFor(c => c.Change).IsInEnum();
    }
}
