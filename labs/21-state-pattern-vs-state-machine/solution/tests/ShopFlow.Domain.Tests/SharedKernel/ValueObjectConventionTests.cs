using System.Reflection;
using System.Runtime.CompilerServices;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Tests.SharedKernel;

/// <summary>
/// Convention tests for every type in ShopFlow.Domain.SharedKernel: a value object must be immutable (no setters,
/// not even `init`, so a `with` expression cannot skip validation) and must override equality.
/// </summary>
public class ValueObjectConventionTests
{
    public static TheoryData<Type> ValueObjectTypes()
    {
        var data = new TheoryData<Type>();
        foreach (var type in typeof(Money).Assembly.GetTypes()
                     .Where(t => t.Namespace == typeof(Money).Namespace && t.IsPublic && !t.IsAbstract))
            data.Add(type);
        return data;
    }

    [Theory]
    [MemberData(nameof(ValueObjectTypes))]
    public void A_value_object_has_no_setters(Type type)
    {
        var writable = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.SetMethod is { IsPublic: true } || IsInitOnly(p))
            .Select(p => p.Name)
            .ToList();

        writable.ShouldBeEmpty($"{type.Name} must be immutable but exposes a setter for: {string.Join(", ", writable)}");
    }

    [Theory]
    [MemberData(nameof(ValueObjectTypes))]
    public void A_value_object_overrides_equality(Type type) =>
        type.GetMethod(nameof(Equals), [typeof(object)])!.DeclaringType.ShouldNotBe(typeof(object),
            $"{type.Name} must compare by value, not by reference");

    [Theory]
    [MemberData(nameof(ValueObjectTypes))]
    public void A_value_object_is_a_class_so_default_cannot_skip_validation(Type type) =>
        type.IsValueType.ShouldBeFalse($"default({type.Name}) would bypass the constructor's validation");

    private static bool IsInitOnly(PropertyInfo property) =>
        property.SetMethod?.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit)) == true;
}
