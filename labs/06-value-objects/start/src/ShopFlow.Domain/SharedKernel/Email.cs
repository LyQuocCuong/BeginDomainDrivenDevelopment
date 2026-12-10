using System.Text.RegularExpressions;
using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.SharedKernel;

/// <summary>A customer e-mail address, normalised to lower case.</summary>
public sealed partial record Email
{
    public Email(string value)
    {
        // TODO Lab 06: trim + ToLowerInvariant (null → ""), reject > 254 chars or no match of Format(),
        //              then assign Value.
        throw new NotImplementedException("TODO Lab 06");
    }

    public string Value { get; }

    public override string ToString() => Value;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex Format();
}
