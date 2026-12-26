using FluentValidation;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Application.Orders.Marketplace;

/// <summary>
/// Lab 37: a marketplace sends the orders it sold for us. <paramref name="CustomerId"/> is the marketplace's own account
/// at ShopFlow — it owes us the money; the buyer is only an e-mail address on the order.
/// </summary>
public sealed record ReceiveMarketplaceFileCommand(string Marketplace, Guid CustomerId, IReadOnlyList<MarketplaceOrderRow> Orders)
    : ICommand<Result<Guid>>;

public sealed class ReceiveMarketplaceFileHandler(ICustomerRepository customers, IMarketplaceImports imports, TimeProvider clock)
    : ICommandHandler<ReceiveMarketplaceFileCommand, Result<Guid>>
{
    public async Task<Result<Guid>> HandleAsync(ReceiveMarketplaceFileCommand command, CancellationToken ct = default)
    {
        var account = await customers.GetAsync(new CustomerId(command.CustomerId), ct);
        if (account is null) return CustomerErrors.NotFound;

        return await imports.ReceiveAsync(new MarketplaceImportHeader(command.Marketplace, account.Id), command.Orders,
            clock.GetUtcNow(), ct);
    }
}

/// <summary>Only what makes the FILE unusable. A bad row must not refuse the other 4 999: it is reported by the import.</summary>
public sealed class ReceiveMarketplaceFileCommandValidator : AbstractValidator<ReceiveMarketplaceFileCommand>
{
    public const int MaxOrders = 50_000;

    public ReceiveMarketplaceFileCommandValidator()
    {
        RuleFor(c => c.CustomerId).NotEmpty();
        RuleFor(c => c.Marketplace).Must(MarketplaceReference.IsValidMarketplace).WithMessage("'{PropertyValue}' is not a marketplace name.");
        RuleFor(c => c.Orders).NotEmpty();
        RuleFor(c => c.Orders.Count).LessThanOrEqualTo(MaxOrders).OverridePropertyName("Orders").When(c => c.Orders is not null);
    }
}

public sealed record GetMarketplaceImportQuery(Guid ImportId) : IQuery<MarketplaceImportReport?>;

public sealed class GetMarketplaceImportHandler(IMarketplaceImports imports) : IQueryHandler<GetMarketplaceImportQuery, MarketplaceImportReport?>
{
    public Task<MarketplaceImportReport?> HandleAsync(GetMarketplaceImportQuery query, CancellationToken ct = default) =>
        imports.ReportAsync(query.ImportId, ct);
}
