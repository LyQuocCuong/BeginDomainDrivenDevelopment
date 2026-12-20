using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using ShopFlow.Ordering.Application.Promotions;
using ShopFlow.Ordering.Domain.Orders.Promotions;
using ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

namespace ShopFlow.Ordering.Infrastructure.Persistence;

public sealed class EfPromotionRepository(OrderingDbContext db) : IPromotionRepository
{
    public Task<Promotion?> FindAsync(string code, CancellationToken ct = default) =>
        db.Promotions.FirstOrDefaultAsync(p => p.Code == Normalized(code), ct);

    public async Task<IReadOnlyList<Promotion>> ListActiveAsync(CancellationToken ct = default) =>
        await db.Promotions.Where(p => p.Status == PromotionStatus.Active).ToListAsync(ct);

    public async Task AddAsync(Promotion promotion, CancellationToken ct = default) => await db.Promotions.AddAsync(promotion, ct);

    internal static string Normalized(string code) => code.Trim().ToUpperInvariant();
}

public sealed class EfPromotionReadModel(OrderingDbContext db) : IPromotionReadModel
{
    public async Task<PromotionDto?> FindAsync(string code, CancellationToken ct = default) =>
        (await db.Promotions.AsNoTracking().FirstOrDefaultAsync(p => p.Code == EfPromotionRepository.Normalized(code), ct))?.ToDto();

    public async Task<IReadOnlyList<PromotionDto>> ListAsync(CancellationToken ct = default) =>
        (await db.Promotions.AsNoTracking().OrderBy(p => p.Code).ToListAsync(ct)).Select(p => p.ToDto()).ToList();
}

/// <summary>Fast tests: the store in a dictionary, seeded with WELCOME-VIP (the same row the migration inserts).</summary>
public sealed class InMemoryPromotionRepository : IPromotionRepository, IPromotionReadModel
{
    private readonly ConcurrentDictionary<string, Promotion> _promotions = new();

    public static InMemoryPromotionRepository WithDemoPromotions()
    {
        var store = new InMemoryPromotionRepository();
        var welcome = PromotionCatalog.WelcomeVip;
        store._promotions[welcome.Code] = welcome;
        return store;
    }

    public Task<Promotion?> FindAsync(string code, CancellationToken ct = default) =>
        Task.FromResult(_promotions.GetValueOrDefault(EfPromotionRepository.Normalized(code)));

    public Task<IReadOnlyList<Promotion>> ListActiveAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Promotion>>(_promotions.Values.Where(p => p.Status == PromotionStatus.Active).ToList());

    public Task AddAsync(Promotion promotion, CancellationToken ct = default)
    {
        _promotions[promotion.Code] = promotion;
        return Task.CompletedTask;
    }

    Task<PromotionDto?> IPromotionReadModel.FindAsync(string code, CancellationToken ct) =>
        Task.FromResult(_promotions.GetValueOrDefault(EfPromotionRepository.Normalized(code))?.ToDto());

    public Task<IReadOnlyList<PromotionDto>> ListAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<PromotionDto>>(_promotions.Values.OrderBy(p => p.Code).Select(p => p.ToDto()).ToList());

    internal IEnumerable<Promotion> All => _promotions.Values;
}

internal static class PromotionMapping
{
    public static PromotionDto ToDto(this Promotion p) =>
        new(p.Code, p.PercentOff, p.Threshold.Amount, p.Segment.Name, p.Status.ToString(), p.StartsAt, p.EndsAt);
}
