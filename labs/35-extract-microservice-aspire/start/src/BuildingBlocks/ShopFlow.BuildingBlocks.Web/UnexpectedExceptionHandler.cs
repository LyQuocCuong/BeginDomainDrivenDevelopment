using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.BuildingBlocks.Application;

namespace ShopFlow.BuildingBlocks.Web;

/// <summary>
/// Lab 19 — last line of defence for EXCEPTIONS (expected errors are Results, Lab 13). Logs the full exception
/// server-side, and answers with a Problem Details body that leaks nothing: no message, no stack trace, no SQL —
/// only a traceId to find the log entry.
/// </summary>
public sealed class UnexpectedExceptionHandler(IProblemDetailsService problems, ILogger<UnexpectedExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        var (status, title, code) = exception switch
        {
            // Malformed JSON, wrong content type… (thrown by Minimal APIs in Development) — the client's fault.
            BadHttpRequestException bad => (bad.StatusCode, "The request could not be read.", "request.malformed"),
            // A conflict in a request that cannot return a Result (Lab 18) — still not a server error.
            ConcurrencyConflictException => (StatusCodes.Status409Conflict, "The data was changed by someone else.", "concurrency.conflict"),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.", "internal"),
        };

        if (status >= 500)
            logger.LogError(exception, "Unhandled exception for {Method} {Path}", http.Request.Method, http.Request.Path);

        http.Response.StatusCode = status;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Type = ErrorHttpMapping.TypeBase + code,
                Extensions = { ["code"] = code },
            },
        });
    }
}
