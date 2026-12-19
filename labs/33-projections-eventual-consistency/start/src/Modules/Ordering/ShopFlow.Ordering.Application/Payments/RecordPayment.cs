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

        switch (command.Payment)
        {
            case PaymentResult.Succeeded paid:
                // Providers re-send a notification until they get our acknowledgement: the second copy changes nothing.
                if (order.Status is not (OrderStatus.Draft or OrderStatus.AwaitingPayment or OrderStatus.Cancelled)
                    && paid.Amount == order.AmountDue)
                    return Result.Success();

                var confirmed = order.ConfirmPayment(paid.Amount);
                if (confirmed.IsFailure) return confirmed;
                await unitOfWork.SaveChangesAsync(ct);
                return Result.Success();

            case PaymentResult.Declined declined:
                // No money moved; the order keeps waiting (the overdue job of Lab 26 cancels it eventually).
                _logger.LogInformation("Payment for order {OrderId} declined: {Reason}", order.Id.Value, declined.Reason);
                return Result.Success();

            default:
                throw new InvalidOperationException($"Unknown payment result {command.Payment.GetType().Name}.");
        }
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
