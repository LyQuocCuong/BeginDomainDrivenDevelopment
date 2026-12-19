using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.SharedKernel;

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
    public Address WithStreet(string street) => new(street, Ward, District, City, Note);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Street.ToUpperInvariant();
        yield return Ward.ToUpperInvariant();
        yield return District.ToUpperInvariant();
        yield return City.ToUpperInvariant();
    }

    public override string ToString() => $"{Street}, {Ward}, {District}, {City}";

    private static string Require(string value, string name) =>
        string.IsNullOrWhiteSpace(value) ? throw new DomainException($"Address {name} is required.") : value.Trim();
}
