using Microsoft.AspNetCore.Http;
using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.BuildingBlocks.Web;

/// <summary>
/// The ONE place that turns an expected business error into HTTP — as RFC 9457 Problem Details
/// (<c>application/problem+json</c>): <c>type</c>, <c>title</c>, <c>status</c>, <c>detail</c>, plus our stable <c>code</c>
/// extension that clients switch on, and <c>errors</c> per field for validation failures.
/// </summary>
public static class ErrorHttpMapping
{
    public const string TypeBase = "https://docs.shopflow.example/errors/";

    public static int StatusCodeOf(Error error) => error.Type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError,
    };

    private static string TitleOf(Error error) => error.Type switch
    {
        ErrorType.Validation => "The request is invalid.",
        ErrorType.NotFound => "The resource was not found.",
        ErrorType.Conflict => "The request conflicts with the current state.",
        _ => "The request failed.",
    };

    public static IResult ToProblem(this Error error)
    {
        var extensions = new Dictionary<string, object?> { ["code"] = error.Code };

        return error.Details is { } details
            ? TypedResults.ValidationProblem(details.ToDictionary(), error.Message, title: TitleOf(error),
                type: TypeBase + error.Code, extensions: extensions)
            : TypedResults.Problem(error.Message, statusCode: StatusCodeOf(error), title: TitleOf(error),
                type: TypeBase + error.Code, extensions: extensions);
    }
}
