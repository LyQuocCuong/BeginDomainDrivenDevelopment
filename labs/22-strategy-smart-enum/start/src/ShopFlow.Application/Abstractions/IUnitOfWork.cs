namespace ShopFlow.Application.Abstractions;

/// <summary>
/// Port: "commit everything this request changed". Implemented by Infrastructure (EF Core: the DbContext's change
/// tracker; in memory: nothing to write). After a SUCCESSFUL commit it dispatches the domain events recorded by the
/// saved aggregates — so a handler never sends an e-mail for an order that was not stored.
/// </summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct = default);
}
