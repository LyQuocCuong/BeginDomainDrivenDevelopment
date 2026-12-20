using System.Reflection;

namespace ShopFlow.BuildingBlocks.Domain;

/// <summary>
/// Lab 22 — ENUMERATION CLASS ("smart enum"): a closed set of named values, like an enum, but each value is an object
/// that can carry data and behaviour (<c>MembershipTier.Gold.DiscountRate</c>) instead of a <c>switch</c> repeated in
/// every class that needs to know about it.
/// <list type="bullet">
///   <item><see cref="All"/> lists the values (reflection over the public static fields of <typeparamref name="TSelf"/>).</item>
///   <item><see cref="FromName"/> / <see cref="TryFromName"/> turn stored or received text back into a value.</item>
///   <item>Equality and ordering use <see cref="Value"/>; <see cref="Name"/> is what we store and show.</item>
/// </list>
/// Written by hand on purpose (≈ 60 lines). Ardalis.SmartEnum offers the same idea as a package; see the README.
/// </summary>
public abstract class Enumeration<TSelf> : IEquatable<TSelf>, IComparable<TSelf>
    where TSelf : Enumeration<TSelf>
{
    private static readonly Lazy<IReadOnlyList<TSelf>> Values = new(() =>
        typeof(TSelf).GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(field => field.FieldType == typeof(TSelf))
            .Select(field => (TSelf)field.GetValue(null)!)
            .OrderBy(value => value.Value)
            .ToList());

    protected Enumeration(int value, string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A value needs a name.", nameof(name));
        Value = value;
        Name = name;
    }

    public int Value { get; }
    public string Name { get; }

    /// <summary>Every value, in <see cref="Value"/> order.</summary>
    public static IReadOnlyList<TSelf> All => Values.Value;

    public static bool TryFromName(string? name, out TSelf value)
    {
        value = All.FirstOrDefault(v => string.Equals(v.Name, name, StringComparison.OrdinalIgnoreCase))!;
        return value is not null;
    }

    /// <summary>For data we wrote ourselves (the database): an unknown name is a bug, so it throws.</summary>
    public static TSelf FromName(string name) =>
        TryFromName(name, out var value)
            ? value
            : throw new ArgumentException($"'{name}' is not a {typeof(TSelf).Name}. Known: {string.Join(", ", All)}.", nameof(name));

    public static TSelf FromValue(int value) =>
        All.FirstOrDefault(v => v.Value == value)
        ?? throw new ArgumentException($"{value} is not a {typeof(TSelf).Name}.", nameof(value));

    public bool Equals(TSelf? other) => other is not null && other.Value == Value;
    public override bool Equals(object? obj) => obj is TSelf other && Equals(other);
    public override int GetHashCode() => Value.GetHashCode();
    public int CompareTo(TSelf? other) => other is null ? 1 : Value.CompareTo(other.Value);
    public override string ToString() => Name;

    public static bool operator ==(Enumeration<TSelf>? left, Enumeration<TSelf>? right) => Equals(left, right);
    public static bool operator !=(Enumeration<TSelf>? left, Enumeration<TSelf>? right) => !Equals(left, right);
    public static bool operator <(Enumeration<TSelf> left, Enumeration<TSelf> right) => left.Value < right.Value;
    public static bool operator >(Enumeration<TSelf> left, Enumeration<TSelf> right) => left.Value > right.Value;
    public static bool operator <=(Enumeration<TSelf> left, Enumeration<TSelf> right) => left.Value <= right.Value;
    public static bool operator >=(Enumeration<TSelf> left, Enumeration<TSelf> right) => left.Value >= right.Value;
}
