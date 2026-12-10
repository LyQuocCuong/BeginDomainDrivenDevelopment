using System.Text.RegularExpressions;
using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.SharedKernel;

/// <summary>A customer e-mail address, normalised to lower case.</summary>
public sealed partial record Email
{
    public Email(string value)
    {
        var normalised = value?.Trim().ToLowerInvariant() ?? "";
        if (normalised.Length > 254 || !Format().IsMatch(normalised))
            throw new DomainException($"'{value}' is not a valid e-mail address.");
        Value = normalised;
    }

    public string Value { get; }

    public override string ToString() => Value;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex Format();
}
