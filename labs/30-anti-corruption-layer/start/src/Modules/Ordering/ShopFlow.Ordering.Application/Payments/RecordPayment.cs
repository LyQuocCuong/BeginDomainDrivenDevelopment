using FluentValidation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Application.Abstractions;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Application.Payments;

/// <summary>Lab 30: a provider told us how a payment ended — already translated by its ACL.</summary>
public sealed record RecordPaymentCommand(PaymentResult Payment) : ICommand<Result>;

/// <summary>
/// Lab 30 — the use case speaks ShopFlow only: <see cref="PaymentResult.Succeeded"/> or
/// <see cref="PaymentResult.Declined"/>. SaoPay's "00" and VíXanh's "SUCCESS" end up HERE as the same thing, so adding a
/// third provider touches its ACL and nothing in this file.
/// </summary>
public sealed class RecordPaymentHandler(
    IOrderRepository orders, IUnitOfWork unitOfWork, ILogger<RecordPaymentHandler>? logger = null)
    : ICommandHandler<RecordPaymentCommand, Result>
{
    private readonly ILogger _logger = logger ?? NullLogger<RecordPaymentHandler>.Instance;

    public async Task<Result> HandleAsync(RecordPaymentCommand command, CancellationToken ct = default)
    {
        var order = await orders.GetAsync(command.Payment.OrderId, ct);
        if (order is null) return OrderErrors.NotFound;

        // TODO Lab 30 (5/5): switch on command.Payment — no provider code here, only ShopFlow's model:
        //  - Succeeded: if the order is ALREADY paid with this amount (status past AwaitingPayment, not Cancelled), it is a
        //    re-sent notification → Success without changes. Otherwise order.ConfirmPayment(paid.Amount); on failure
        //    return it; on success SaveChangesAsync and return Success.
        //  - Declined: log it (_logger) and return Success — the order keeps waiting for a payment.
        _ = unitOfWork;
        _logger.LogWarning("TODO Lab 30: record {Payment}", command.Payment);
        throw new NotImplementedException("TODO Lab 30: record the payment");
    }
}

/// <summary>The ACL already checked the provider's message; this only guards the command's own shape.</summary>
public sealed class RecordPaymentCommandValidator : AbstractValidator<RecordPaymentCommand>
{
    public RecordPaymentCommandValidator()
    {
        RuleFor(c => c.Payment).NotNull();
        RuleFor(c => c.Payment.OrderId.Value).NotEmpty().When(c => c.Payment is not null);
        RuleFor(c => ((PaymentResult.Succeeded)c.Payment).Amount.Amount).GreaterThan(0m)
            .When(c => c.Payment is PaymentResult.Succeeded);
    }
}
