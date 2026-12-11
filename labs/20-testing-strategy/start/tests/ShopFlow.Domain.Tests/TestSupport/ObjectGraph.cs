using System.Collections;
using System.Reflection;

namespace ShopFlow.Domain.Tests.TestSupport;

/// <summary>
/// Counts the distinct objects reachable from a root by following instance fields — roughly what an ORM has to
/// load (and track for changes) to give you that aggregate.
/// </summary>
public static class ObjectGraph
{
    public static int Count(object root)
    {
        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
        Visit(root, seen);
        return seen.Count;
    }

    private static void Visit(object? value, HashSet<object> seen)
    {
        if (value is null || value is Pointer || value.GetType().IsPrimitive || value is decimal or Guid or Type) return;

        if (!value.GetType().IsValueType && !seen.Add(value)) return;
        if (value is string) return;

        if (value is Array array)
        {
            foreach (var item in array) Visit(item, seen);
            return;
        }

        for (var type = value.GetType(); type is not null && type != typeof(object); type = type.BaseType)
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                Visit(field.GetValue(value), seen);
    }
}
