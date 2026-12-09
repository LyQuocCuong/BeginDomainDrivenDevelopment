namespace ShopFlow.EventCatalog.Inventory;

public sealed record StockReserved(Guid OrderId, string Sku, int Quantity, DateTimeOffset ExpiresAt,
    DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record StockReservationFailed(Guid OrderId, string Sku, int Requested, int Available,
    DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record StockReservationExpired(Guid OrderId, string Sku, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record StockReleased(Guid OrderId, string Sku, int Quantity, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record StockReceived(string Sku, int Quantity, string SupplierDeliveryNote,
    DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary>Result of a stock count. "Adjusted" is the warehouse's own word, not a CRUD "update".</summary>
public sealed record StockAdjusted(string Sku, int CountedQuantity, int Difference, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record ReturnedItemRestocked(Guid OrderId, string Sku, int Quantity, DateTimeOffset OccurredAt) : IDomainEvent;
