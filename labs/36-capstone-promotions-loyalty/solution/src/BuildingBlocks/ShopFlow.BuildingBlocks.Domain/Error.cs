namespace ShopFlow.BuildingBlocks.Domain;

public enum ErrorType
{
    /// <summary>The request itself is not acceptable (bad coupon code, unknown product…). → 400</summary>
    Validation,

    /// <summary>Something the request refers to does not exist. → 404</summary>
    NotFound,

    /// <summary>A business rule refuses the command in the CURRENT state (order already paid…). → 409</summary>
    Conflict,
}

/// <summary>
/// An EXPECTED business failure: a stable machine-readable code (clients and translations rely on it) plus a sentence
/// for humans. Errors are values — listed in catalogs such as <c>OrderErrors</c>, compared by code in tests.
/// </summary>
public sealed record Error(string Code, string Message, ErrorType Type = ErrorType.Conflict)
{
    /// <summary>Optional per-field details, e.g. { "Lines[0].Quantity": ["…"] } for input validation (Lab 15).</summary>
    public IReadOnlyDictionary<string, string[]>? Details { get; init; }

    public static Error Validation(string code, string message) => new(code, message, ErrorType.Validation);

    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound);

    // Two errors are "the same error" when their codes match; the message may carry details (amounts, SKUs).
    public bool Equals(Error? other) => other is not null && other.Code == Code;

    public override int GetHashCode() => Code.GetHashCode();
}
