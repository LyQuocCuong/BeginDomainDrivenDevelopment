using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Customers;

public sealed record CustomerRegistered(CustomerId CustomerId, Email Email) : IDomainEvent;
