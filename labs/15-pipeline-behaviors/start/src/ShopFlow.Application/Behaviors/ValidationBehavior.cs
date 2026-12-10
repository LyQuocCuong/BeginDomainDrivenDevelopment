using FluentValidation;
using ShopFlow.Application.Abstractions;
using ShopFlow.Domain.Common;

namespace ShopFlow.Application.Behaviors;

/// <summary>
/// INPUT validation, before the handler runs: is the request well-formed (required fields, formats, ranges)?
/// It does NOT check business rules that need state ("customer has 3 unpaid orders") — those stay in the domain.
/// Fail fast: a malformed request never loads an aggregate, and the client gets every field error at once.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResult>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResult>
{
    public const string ErrorCode = "validation.failed";

    // TODO Lab 15: run every validator, collect ALL failures.
    //   - none → return await next();
    //   - some → Error.Validation(ErrorCode, all messages) with Details = failures grouped by PropertyName,
    //            returned through FailureFactory.TryCreate<TResult>, or throw new ValidationException(failures).
    public Task<TResult> HandleAsync(TRequest request, Func<Task<TResult>> next, CancellationToken ct = default)
    {
        _ = (request, validators, ct);
        return next();
    }
}
