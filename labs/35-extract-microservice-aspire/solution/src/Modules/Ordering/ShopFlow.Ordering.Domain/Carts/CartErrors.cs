using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Carts;

public static class CartErrors
{
    public static readonly Error Full =
        Error.Validation("cart.full", $"A cart can hold at most {Cart.MaxItems} different products.");

    public static Error ItemNotFound(Sku sku) => Error.NotFound("cart.item_not_found", $"The cart has no {sku}.");

    public static readonly Error Empty = Error.Validation("cart.empty", "An empty cart cannot be checked out.");
}
