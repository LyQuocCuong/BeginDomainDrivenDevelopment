using FluentValidation;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Application.Orders;

/// <summary>Lab 37: run by a scheduler — orders closed for more than two years leave the back-office list.</summary>
public sealed record ArchiveClosedOrdersCommand : ICommand<ArchiveReport>;

public sealed record ArchiveReport(int Archived);

/// <summary>
/// Lab 37 — port for a SET-BASED change: "do this to every order that satisfies the specification", without loading one.
/// Only for changes nobody reacts to: no aggregate is loaded, so no domain event is raised, and nothing is dispatched.
/// It takes a <see cref="Specification{T}"/>, not a filter of its own: the rule stays in the domain.
/// </summary>
public interface IOrderArchive
{
    /// <returns>How many orders were archived.</returns>
    Task<int> ArchiveAsync(Specification<Order> which, DateTimeOffset at, CancellationToken ct = default);
}

public sealed class ArchiveClosedOrdersHandler(IOrderArchive archive, TimeProvider clock)
    : ICommandHandler<ArchiveClosedOrdersCommand, ArchiveReport>
{
    public async Task<ArchiveReport> HandleAsync(ArchiveClosedOrdersCommand command, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        return new ArchiveReport(await archive.ArchiveAsync(new ArchivableOrder(now), now, ct));
    }
}

public sealed class ArchiveClosedOrdersCommandValidator : AbstractValidator<ArchiveClosedOrdersCommand>;
