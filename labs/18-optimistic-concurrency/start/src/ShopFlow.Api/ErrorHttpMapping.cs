using ShopFlow.Domain.Common;

namespace ShopFlow.Api;

/// <summary>
/// The ONE place that turns an expected business error into HTTP. The domain says WHAT went wrong (code + type);
/// the API decides how the web expresses it. Lab 19 replaces the anonymous body with RFC 9457 ProblemDetails.
/// </summary>
public static class ErrorHttpMapping
{
    public static int StatusCodeOf(Error error) => error.Type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError,
    };

    public static IResult ToHttpResult(this Error error) =>
        Results.Json(new { code = error.Code, error = error.Message, details = error.Details }, statusCode: StatusCodeOf(error));
}
