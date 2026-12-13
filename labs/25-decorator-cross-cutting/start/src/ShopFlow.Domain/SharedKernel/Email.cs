using System.Text.RegularExpressions;
using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.SharedKernel;

/// <summary>A customer e-mail address, normalised to lower case.</summary>
public sealed partial record Email
{
    public Email(string value)
    {
        if (!IsValid(value))
            throw new DomainException($"'{value}' is not a valid e-mail address.");
        Value = Normalise(value);
    }

    public string Value { get; }

    /// <summary>The same rule the constructor enforces — for input validators that must not duplicate it (Lab 15).</summary>
    public static bool IsValid(string? value)
    {
        var normalised = Normalise(value);
        return normalised.Length <= 254 && Format().IsMatch(normalised);
    }

    private static string Normalise(string? value) => value?.Trim().ToLowerInvariant() ?? "";

    public override string ToString() => Value;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex Format();
}
