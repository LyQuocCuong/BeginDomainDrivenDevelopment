using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ShopFlow.Application.Abstractions;
using ShopFlow.Domain.Common;

namespace ShopFlow.Application.Behaviors;

/// <summary>
/// One log line per use case — name, outcome, duration — written ONCE here instead of in every handler.
/// Expected failures (a Result with an error code) are Information, not Error: they are business as usual (Lab 13).
/// </summary>
public sealed class LoggingBehavior<TRequest, TResult>(ILogger<LoggingBehavior<TRequest, TResult>>? logger = null)
    : IPipelineBehavior<TRequest, TResult>
{
    private readonly ILogger _logger = logger ?? NullLogger<LoggingBehavior<TRequest, TResult>>.Instance;

    // TODO Lab 15: time the call to next() and write ONE line:
    //   success        → Information "{UseCase} succeeded in {ElapsedMs} ms"
    //   Result failure → Information "{UseCase} refused with {ErrorCode} in {ElapsedMs} ms"
    //   exception      → Error "{UseCase} crashed after {ElapsedMs} ms", then rethrow.
    public Task<TResult> HandleAsync(TRequest request, Func<Task<TResult>> next, CancellationToken ct = default)
    {
        _ = (request, ct, _logger);
        return next();
    }
}
