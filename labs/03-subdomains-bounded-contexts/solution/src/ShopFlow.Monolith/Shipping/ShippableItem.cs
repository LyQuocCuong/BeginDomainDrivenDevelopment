using ShopFlow.SharedKernel;

namespace ShopFlow.Shipping;

/// <summary>Shipping's view of a product: what it takes to MOVE it (packed weight, box size, fragility).</summary>
public sealed class ShippableItem(Sku sku, double packedWeightKg, double lengthCm, double widthCm, double heightCm,
    bool isFragile = false)
{
    public Sku Sku { get; } = sku;
    public double PackedWeightKg { get; private set; } = packedWeightKg;
    public double LengthCm { get; } = lengthCm;
    public double WidthCm { get; } = widthCm;
    public double HeightCm { get; } = heightCm;
    public bool IsFragile { get; } = isFragile;

    /// <summary>Carriers charge by max(actual weight, volumetric weight = L x W x H / 6000).</summary>
    public double ChargeableWeightKg => Math.Max(PackedWeightKg, LengthCm * WidthCm * HeightCm / 6000);

    public void Reweigh(double packedWeightKg) => PackedWeightKg = packedWeightKg;
}

public static class ShippingRates
{
    public const decimal BaseFee = 30_000m;
    public const decimal PerExtraKg = 5_000m;

    public static decimal FeeFor(ShippableItem item)
    {
        var extraKg = (decimal)Math.Ceiling(Math.Max(0, item.ChargeableWeightKg - 1));
        return BaseFee + extraKg * PerExtraKg;
    }
}
