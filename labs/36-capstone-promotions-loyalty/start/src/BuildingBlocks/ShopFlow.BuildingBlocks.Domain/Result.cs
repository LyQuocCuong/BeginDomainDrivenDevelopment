namespace ShopFlow.BuildingBlocks.Domain;

/// <summary>
/// The outcome of an operation that can fail in an EXPECTED way. The failure is part of the method's signature —
/// the caller cannot "forget" it the way it can forget to catch an exception.
/// Unexpected failures (bugs, broken invariants, a database that is down) are still exceptions.
/// </summary>
public class Result
{
    private readonly Error? _error;

    protected Result(Error? error) => _error = error;

    public bool IsSuccess => _error is null;
    public bool IsFailure => !IsSuccess;

    public Error Error => _error ?? throw new InvalidOperationException("A successful result has no error.");

    public static Result Success() => new(null);

    public static Result Failure(Error error) => new(error);

    public static Result<T> Success<T>(T value) => Result<T>.Success(value);

    public static implicit operator Result(Error error) => Failure(error);
}

public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T? value, Error? error) : base(error) => _value = value;

    /// <summary>Reading the value of a failure is a programming error, hence an exception.</summary>
    public T Value => IsSuccess ? _value! : throw new InvalidOperationException($"Failed result ({Error.Code}) has no value.");

    public static Result<T> Success(T value) => new(value, null);

    public static new Result<T> Failure(Error error) => new(default, error);

    public static implicit operator Result<T>(T value) => Success(value);

    public static implicit operator Result<T>(Error error) => Failure(error);
}
