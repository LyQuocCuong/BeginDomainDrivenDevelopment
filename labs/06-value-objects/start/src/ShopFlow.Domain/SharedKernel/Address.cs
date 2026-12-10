using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.SharedKernel;

/// <summary>
/// A Vietnamese delivery address. Written with the ValueObject base class (not a record) to compare both styles:
/// here we decide the equality components ourselves — the free-text Note for the courier does not make two
/// addresses different.
/// </summary>
public sealed class Address : ValueObject
{
    public Address(string street, string ward, string district, string city, string? note = null)
    {
        Street = Require(street, nameof(street));
        Ward = Require(ward, nameof(ward));
        District = Require(district, nameof(district));
        City = Require(city, nameof(city));
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
    }

    public string Street { get; }
    public string Ward { get; }
    public string District { get; }
    public string City { get; }
    public string? Note { get; }

    /// <summary>Side-effect-free: returns a NEW address, the original is untouched.</summary>
    // TODO Lab 06: return a NEW address with the street changed (keep every other part, including Note).
    public Address WithStreet(string street) => throw new NotImplementedException("TODO Lab 06");

    // TODO Lab 06: yield Street, Ward, District, City — upper-cased so comparison ignores letter case.
    //              Do NOT yield Note: the courier note does not make two addresses different.
    protected override IEnumerable<object?> GetEqualityComponents() => throw new NotImplementedException("TODO Lab 06");

    public override string ToString() => $"{Street}, {Ward}, {District}, {City}";

    private static string Require(string value, string name) =>
        string.IsNullOrWhiteSpace(value) ? throw new DomainException($"Address {name} is required.") : value.Trim();
}
