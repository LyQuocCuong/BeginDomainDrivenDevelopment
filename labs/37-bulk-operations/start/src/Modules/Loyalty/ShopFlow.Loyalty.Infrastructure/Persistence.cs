using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Loyalty.Application;
using ShopFlow.Loyalty.Domain;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.Runtime;

namespace ShopFlow.Loyalty.Infrastructure;

internal sealed class EfLoyaltyAccountRepository(LoyaltyDbContext db) : ILoyaltyAccountRepository
{
    public async Task<LoyaltyAccount?> GetAsync(MemberId member, CancellationToken ct = default) =>
        await db.Accounts.FirstOrDefaultAsync(a => a.Id == member, ct);

    public async Task AddAsync(LoyaltyAccount account, CancellationToken ct = default) => await db.Accounts.AddAsync(account, ct);
}

/// <summary>Same as Ordering's EfUnitOfWork (Lab 29): the tier change leaves through Wolverine's outbox, in the account's transaction.</summary>
internal sealed class EfLoyaltyUnitOfWork(
    LoyaltyDbContext db, IDomainEventDispatcher events, LoyaltyIntegrationEvents integrationEvents, IDbContextOutbox outbox)
    : ILoyaltyUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        var raised = db.ChangeTracker.Entries<IHasDomainEvents>().SelectMany(e => e.Entity.PullDomainEvents()).ToList();

        outbox.Enroll(db);
        foreach (var integrationEvent in integrationEvents.ToIntegrationEvents(raised))
            await outbox.PublishAsync(integrationEvent);

        try
        {
            await outbox.SaveChangesAndFlushMessagesAsync(MultiFlushMode.AllowMultiples, ct);
        }
        catch (DbUpdateConcurrencyException conflict)
        {
            throw new ConcurrencyConflictException("The loyalty account was changed by another message since it was loaded.", conflict);
        }

        await events.DispatchAsync(raised, ct);
    }
}

internal sealed class EfLoyaltyReadModel(LoyaltyDbContext db) : ILoyaltyReadModel
{
    public async Task<LoyaltyAccountDto?> FindAsync(Guid customerId, CancellationToken ct = default) =>
        (await db.Accounts.AsNoTracking().FirstOrDefaultAsync(a => a.Id == new MemberId(customerId), ct))?.ToDto();
}

/// <summary>Fast tests: accounts in a dictionary, seeded with the demo members.</summary>
public sealed class InMemoryLoyaltyAccounts : ILoyaltyAccountRepository, ILoyaltyReadModel
{
    private readonly ConcurrentDictionary<MemberId, LoyaltyAccount> _accounts = new();

    public static InMemoryLoyaltyAccounts WithDemoMembers()
    {
        var accounts = new InMemoryLoyaltyAccounts();
        foreach (var account in DemoMembers.All()) accounts._accounts[account.Id] = account;
        return accounts;
    }

    public Task<LoyaltyAccount?> GetAsync(MemberId member, CancellationToken ct = default) =>
        Task.FromResult(_accounts.GetValueOrDefault(member));

    public Task AddAsync(LoyaltyAccount account, CancellationToken ct = default)
    {
        _accounts[account.Id] = account;
        return Task.CompletedTask;
    }

    public Task<LoyaltyAccountDto?> FindAsync(Guid customerId, CancellationToken ct = default) =>
        Task.FromResult(_accounts.GetValueOrDefault(new MemberId(customerId))?.ToDto());

    internal IEnumerable<LoyaltyAccount> All => _accounts.Values;
}

/// <summary>In memory: no transaction, no outbox — the tier change is published in process after the "commit" (tests only).</summary>
internal sealed class InMemoryLoyaltyUnitOfWork(
    InMemoryLoyaltyAccounts accounts, IDomainEventDispatcher events, LoyaltyIntegrationEvents integrationEvents,
    LoyaltyEventLog log, IMessageBus? bus = null) : ILoyaltyUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        var raised = accounts.All.SelectMany(a => a.PullDomainEvents()).ToList();
        await events.DispatchAsync(raised, ct);

        var published = integrationEvents.ToIntegrationEvents(raised);
        log.Record(published);
        if (bus is not null)
            foreach (var integrationEvent in published)
                await bus.PublishAsync(integrationEvent);
    }
}

/// <summary>What Loyalty published (in memory) — lets a test check the contract without a broker.</summary>
public sealed class LoyaltyEventLog
{
    private readonly ConcurrentQueue<object> _published = new();

    public IReadOnlyList<object> Published => [.. _published];

    internal void Record(IEnumerable<object> events)
    {
        foreach (var e in events) _published.Enqueue(e);
    }
}
