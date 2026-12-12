using ShopFlow.Domain.Common;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Customers;

public sealed record CustomerRegistered(CustomerId CustomerId, Email Email) : IDomainEvent;
