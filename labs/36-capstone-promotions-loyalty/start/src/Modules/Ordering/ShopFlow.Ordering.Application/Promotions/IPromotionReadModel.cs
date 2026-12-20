namespace ShopFlow.Ordering.Application.Promotions;

/// <summary>A promotion as Marketing's screen lists it.</summary>
public sealed record PromotionDto(
    string Code, decimal PercentOff, decimal SubtotalOver, string Segment, string Status,
    DateTimeOffset StartsAt, DateTimeOffset? EndsAt);

/// <summary>Lab 36 — the read side of the promotions store (queries never use IPromotionRepository).</summary>
public interface IPromotionReadModel
{
    Task<PromotionDto?> FindAsync(string code, CancellationToken ct = default);

    Task<IReadOnlyList<PromotionDto>> ListAsync(CancellationToken ct = default);
}
