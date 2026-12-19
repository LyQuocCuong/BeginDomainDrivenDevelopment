using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.TestKit;

/// <summary>Result assertions shared by every test project (Lab 20: was copy-pasted in two projects).</summary>

public static class ResultAssertions
{
    public static void ShouldSucceed(this Result result) =>
        result.IsSuccess.ShouldBeTrue(result.IsFailure ? $"{result.Error.Code}: {result.Error.Message}" : null);

    public static T ShouldSucceed<T>(this Result<T> result)
    {
        ((Result)result).ShouldSucceed();
        return result.Value;
    }

    /// <summary>Errors are compared by CODE — the stable contract — not by their message.</summary>
    public static void ShouldFailWith(this Result result, Error expected)
    {
        result.IsFailure.ShouldBeTrue($"expected {expected.Code} but the command succeeded");
        result.Error.Code.ShouldBe(expected.Code);
    }

    public static void ShouldFailWith(this Result result, string expectedCode)
    {
        result.IsFailure.ShouldBeTrue($"expected {expectedCode} but the command succeeded");
        result.Error.Code.ShouldBe(expectedCode);
    }
}
