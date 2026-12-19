using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.Ordering.Domain.Customers;

public static class CustomerErrors
{
    public static readonly Error NotFound = Error.NotFound("customer.not_found", "The customer does not exist.");
}
