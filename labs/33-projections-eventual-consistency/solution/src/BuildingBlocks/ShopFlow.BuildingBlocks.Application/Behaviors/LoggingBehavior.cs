using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.BuildingBlocks.Application.Behaviors;

/// <summary>
/// One log line per use case — name, outcome, duration — written ONCE here instead of in every handler.
/// Expected failures (a Result with an error code) are Information, not Error: they are business as usual (Lab 13).
/// </summary>
public sealed class LoggingBehavior<TRequest, TResult>(ILogger<LoggingBehavior<TRequest, TResult>>? logger = null)
    : IPipelineBehavior<TRequest, TResult>
{
    private readonly ILogger _logger = logger ?? NullLogger<LoggingBehavior<TRequest, TResult>>.Instance;

    public async Task<TResult> HandleAsync(TRequest request, Func<Task<TResult>> next, CancellationToken ct = default)
    {
        var name = typeof(TRequest).Name;
        var watch = Stopwatch.StartNew();
        try
        {
            var result = await next();
            if (result is Result { IsFailure: true } failed)
                _logger.LogInformation("{UseCase} refused with {ErrorCode} in {ElapsedMs} ms", name, failed.Error.Code, watch.ElapsedMilliseconds);
            else
                _logger.LogInformation("{UseCase} succeeded in {ElapsedMs} ms", name, watch.ElapsedMilliseconds);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{UseCase} crashed after {ElapsedMs} ms", name, watch.ElapsedMilliseconds);
            throw;   // never swallow the unexpected (Lab 13)
        }
    }
}
