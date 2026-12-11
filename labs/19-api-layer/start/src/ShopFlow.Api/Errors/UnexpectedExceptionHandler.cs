using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Application.Abstractions;

namespace ShopFlow.Api.Errors;

/// <summary>
/// Lab 19 — last line of defence for EXCEPTIONS (expected errors are Results, Lab 13). Logs the full exception
/// server-side, and answers with a Problem Details body that leaks nothing: no message, no stack trace, no SQL —
/// only a traceId to find the log entry.
/// </summary>
internal sealed class UnexpectedExceptionHandler(IProblemDetailsService problems, ILogger<UnexpectedExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        // TODO Lab 19: map the exception to (status, title, code):
        //   BadHttpRequestException bad → (bad.StatusCode, "The request could not be read.", "request.malformed")
        //   ConcurrencyConflictException → (409, "The data was changed by someone else.", "concurrency.conflict")
        //   anything else               → (500, "An unexpected error occurred.", "internal")
        // Log the exception (LogError) only for 5xx; set http.Response.StatusCode; then
        //   return await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = http, ProblemDetails = new ProblemDetails
        //       { Status = …, Title = …, Type = ErrorHttpMapping.TypeBase + code, Extensions = { ["code"] = code } } });
        // NEVER put exception.Message or the stack trace in the response.
        _ = (problems, logger, exception, http, ct);
        return false;   // not handled → the framework's default 500
    }
}
