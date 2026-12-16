using FluentValidation;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.BuildingBlocks.Application.Behaviors;

/// <summary>
/// INPUT validation, before the handler runs: is the request well-formed (required fields, formats, ranges)?
/// It does NOT check business rules that need state ("customer has 3 unpaid orders") — those stay in the domain.
/// Fail fast: a malformed request never loads an aggregate, and the client gets every field error at once.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResult>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResult>
{
    public const string ErrorCode = "validation.failed";

    public async Task<TResult> HandleAsync(TRequest request, Func<Task<TResult>> next, CancellationToken ct = default)
    {
        var failures = new List<FluentValidation.Results.ValidationFailure>();
        foreach (var validator in validators)
            failures.AddRange((await validator.ValidateAsync(request, ct)).Errors);

        if (failures.Count == 0) return await next();

        var error = Error.Validation(ErrorCode, string.Join(" ", failures.Select(f => f.ErrorMessage).Distinct())) with
        {
            Details = failures.GroupBy(f => f.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(f => f.ErrorMessage).ToArray()),
        };

        return FailureFactory.TryCreate<TResult>(error, out var failure)
            ? failure
            : throw new ValidationException(failures);   // a query returning a DTO has no way to say "invalid"
    }
}
