namespace ShopFlow.Loyalty.Application;

/// <summary>Loyalty's own unit of work — one module, one transaction boundary (it never commits Ordering's data).</summary>
public interface ILoyaltyUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct = default);
}

/// <summary>One line of the member's points history, as the app shows it.</summary>
public sealed record PointsEntryDto(string Kind, Guid OrderId, int Points, DateTimeOffset At);

public sealed record LoyaltyAccountDto(
    Guid CustomerId, string Tier, int Balance, string? NextTier, int PointsToNextTier, IReadOnlyList<PointsEntryDto> History);

/// <summary>The read side (Lab 17): queries never load aggregates through a repository.</summary>
public interface ILoyaltyReadModel
{
    Task<LoyaltyAccountDto?> FindAsync(Guid customerId, CancellationToken ct = default);
}
