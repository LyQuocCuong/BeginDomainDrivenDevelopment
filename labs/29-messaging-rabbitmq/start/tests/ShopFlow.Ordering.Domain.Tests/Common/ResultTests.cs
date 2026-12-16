using System.Reflection;
using System.Text.RegularExpressions;
using ShopFlow.Ordering.Domain.Carts;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Domain.Tests.Common;

public class ResultTests
{
    [Fact]
    public void A_success_has_no_error()
    {
        var result = Result.Success();

        result.IsSuccess.ShouldBeTrue();
        Should.Throw<InvalidOperationException>(() => result.Error);
    }

    [Fact]
    public void An_error_converts_implicitly_into_a_failure()
    {
        Result result = OrderErrors.NotPaid;

        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(OrderErrors.NotPaid);
    }

    [Fact]
    public void A_value_converts_implicitly_into_a_success()
    {
        Result<int> result = 42;

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(42);
    }

    [Fact]
    public void Reading_the_value_of_a_failure_is_a_programming_error()
    {
        Result<int> result = OrderErrors.NotPaid;

        Should.Throw<InvalidOperationException>(() => result.Value).Message.ShouldContain("order.not_paid");
    }

    [Fact]
    public void Errors_are_equal_when_their_codes_are_equal_whatever_the_details() =>
        OrderErrors.LineNotFound(new("IP16-128")).ShouldBe(OrderErrors.LineNotFound(new("CASE-01")));

    // ---- The error catalogs are a contract with the clients ----

    private static IEnumerable<Error> CatalogErrors() =>
        new[] { typeof(OrderErrors), typeof(CartErrors), typeof(ShopFlow.Ordering.Domain.Customers.CustomerErrors) }
            .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static))
            .Where(f => f.FieldType == typeof(Error))
            .Select(f => (Error)f.GetValue(null)!);

    [Fact]
    public void Every_error_code_is_unique() =>
        CatalogErrors().GroupBy(e => e.Code).Where(g => g.Count() > 1).Select(g => g.Key).ShouldBeEmpty();

    [Fact]
    public void Every_error_code_looks_like_context_dot_snake_case() =>
        CatalogErrors().Where(e => !Regex.IsMatch(e.Code, @"^[a-z]+\.[a-z_]+$")).Select(e => e.Code).ShouldBeEmpty();

    [Theory]
    [InlineData(typeof(Order))]
    [InlineData(typeof(Cart))]
    public void Commands_that_can_be_refused_return_a_result_instead_of_throwing(Type aggregate) =>
        aggregate.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName && m.ReturnType == typeof(void) && m.Name != nameof(Cart.Clear))
            .Select(m => m.Name)
            .ShouldBeEmpty();
}
