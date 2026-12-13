using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.Customers;

public static class CustomerErrors
{
    public static readonly Error NotFound = Error.NotFound("customer.not_found", "The customer does not exist.");
}
