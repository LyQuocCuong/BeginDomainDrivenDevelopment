using ShopFlow.Domain.Common;

namespace ShopFlow.Api;

/// <summary>
/// The ONE place that turns an expected business error into HTTP. The domain says WHAT went wrong (code + type);
/// the API decides how the web expresses it. Lab 19 replaces the anonymous body with RFC 9457 ProblemDetails.
/// </summary>
public static class ErrorHttpMapping
{
    // TODO Lab 13: Validation → 400, NotFound → 404, Conflict → 409.
    public static int StatusCodeOf(Error error) => StatusCodes.Status500InternalServerError;

    public static IResult ToHttpResult(this Error error) =>
        Results.Json(new { code = error.Code, error = error.Message }, statusCode: StatusCodeOf(error));
}
