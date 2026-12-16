using System.Linq.Expressions;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Tests.TestSupport;

namespace ShopFlow.Ordering.Domain.Tests.Common;

/// <summary>Lab 23 — the building block on its own, with plain numbers: leaves, And / Or / Not, and the tree shape.</summary>
public class SpecificationTests
{
    private static readonly Specification<int> Even = Specification<int>.Where("even", n => n % 2 == 0);
    private static readonly Specification<int> Positive = Specification<int>.Where("positive", n => n > 0);

    [Theory]
    [InlineData(4, true)]
    [InlineData(3, false)]
    public void A_leaf_answers_for_one_candidate(int n, bool expected) => Even.IsSatisfiedBy(n).ShouldBe(expected);

    [Theory]
    [InlineData(4, true, true, false)]
    [InlineData(-4, false, true, false)]
    [InlineData(3, false, true, true)]
    [InlineData(-3, false, false, true)]
    public void And_or_not_combine_like_boolean_logic(int n, bool evenAndPositive, bool evenOrPositive, bool notEven)
    {
        Even.And(Positive).IsSatisfiedBy(n).ShouldBe(evenAndPositive);
        Even.Or(Positive).IsSatisfiedBy(n).ShouldBe(evenOrPositive);
        Even.Not().IsSatisfiedBy(n).ShouldBe(notEven);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(-4)]
    [InlineData(3)]
    [InlineData(-3)]
    public void The_operators_are_the_same_composites(int n)
    {
        (Even & Positive).IsSatisfiedBy(n).ShouldBe(Even.And(Positive).IsSatisfiedBy(n));
        (Even | Positive).IsSatisfiedBy(n).ShouldBe(Even.Or(Positive).IsSatisfiedBy(n));
        (!Even).IsSatisfiedBy(n).ShouldBe(Even.Not().IsSatisfiedBy(n));
    }

    [Fact]
    public void A_composite_is_described_in_words() =>
        Even.And(Positive.Or(Even.Not())).Description.ShouldBe("(even AND (positive OR NOT even))");

    [Fact]
    public void A_composite_is_one_lambda_with_one_parameter_and_no_invoke()
    {
        var rule = Even.And(Positive).Or(Even.Not()).ToExpression();

        // EF Core translates a plain tree. Two different parameters, or an Invoke of another lambda, is what a naive
        // "Expression.AndAlso(left.Body, right.Body)" leaves behind — and it fails at query time, not at compile time.
        var parameters = ExpressionNodes.Of<ParameterExpression>(rule.Body).Distinct().ToList();
        parameters.ShouldBe([rule.Parameters.Single()]);
        ExpressionNodes.Of<InvocationExpression>(rule.Body).ShouldBeEmpty();
    }

    [Fact]
    public void A_rule_about_a_part_is_reused_for_the_whole()
    {
        var hasEvenLength = Even.For<string>(text => text.Length);

        hasEvenLength.IsSatisfiedBy("ab").ShouldBeTrue();
        hasEvenLength.IsSatisfiedBy("abc").ShouldBeFalse();
        hasEvenLength.Description.ShouldBe("even");
    }
}
