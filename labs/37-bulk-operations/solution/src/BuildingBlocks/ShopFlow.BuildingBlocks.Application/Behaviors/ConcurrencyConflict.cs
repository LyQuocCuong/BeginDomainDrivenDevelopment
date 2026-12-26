using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.BuildingBlocks.Application.Behaviors;

/// <summary>Lab 18's error under a name that needs no type arguments (Lab 37 compares with it).</summary>
public static class ConcurrencyConflict
{
    public static readonly Error Error = new("concurrency.conflict",
        "Someone else changed this data at the same time. Reload it and try again.", ErrorType.Conflict);
}
