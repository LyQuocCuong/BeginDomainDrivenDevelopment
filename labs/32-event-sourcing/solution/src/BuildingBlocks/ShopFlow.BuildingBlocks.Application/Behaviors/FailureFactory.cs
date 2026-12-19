using System.Collections.Concurrent;
using System.Reflection;
using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.BuildingBlocks.Application.Behaviors;

/// <summary>
/// Behaviors are generic over TResult but must be able to answer "failure" without calling the handler.
/// When TResult is <see cref="Result"/> or <see cref="Result{T}"/> we can build that failure; otherwise there is no way to
/// express an expected failure in the type, and the caller gets an exception instead.
/// </summary>
internal static class FailureFactory
{
    private static readonly ConcurrentDictionary<Type, Func<Error, object>?> Factories = new();

    public static bool TryCreate<TResult>(Error error, out TResult failure)
    {
        var factory = Factories.GetOrAdd(typeof(TResult), Build);
        failure = factory is null ? default! : (TResult)factory(error);
        return factory is not null;
    }

    private static Func<Error, object>? Build(Type resultType)
    {
        if (resultType == typeof(Result)) return Result.Failure;
        if (!resultType.IsGenericType || resultType.GetGenericTypeDefinition() != typeof(Result<>)) return null;

        var failure = resultType.GetMethod(nameof(Result.Failure), BindingFlags.Public | BindingFlags.Static, [typeof(Error)])!;
        return error => failure.Invoke(null, [error])!;
    }
}
