using System.Linq.Expressions;
using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.Ordering.Domain.Orders;

/// <summary>
/// Lab 37: "closed for good" — delivered, cancelled or refunded, and placed more than two years ago. The rule is a
/// SPECIFICATION (Lab 23) because two paths need it: <see cref="Order.Archive"/> asks it about ONE order in memory, the
/// yearly job hands it to the database as the WHERE of one UPDATE over a million rows. One rule, written once.
/// An order without a <see cref="Order.PlacedAt"/> (before Lab 26) is never archived — in C# and in SQL alike.
/// </summary>
public sealed class ArchivableOrder(DateTimeOffset now) : Specification<Order>
{
    public const int YearsKept = 2;

    private readonly DateTimeOffset _cutoff = now.ToUniversalTime().AddYears(-YearsKept);

    public override Expression<Func<Order, bool>> ToExpression()
    {
        // TODO Lab 37 (1): not archived yet, status Delivered / Cancelled / Refunded, placed before the cutoff.
        //   Use only comparisons EF Core can translate: the same expression becomes the WHERE of an UPDATE.
        var cutoff = _cutoff;
        return order => order.PlacedAt < cutoff && false;
    }

    public override string Description => $"closed and placed before {_cutoff:yyyy-MM-dd}";
}
