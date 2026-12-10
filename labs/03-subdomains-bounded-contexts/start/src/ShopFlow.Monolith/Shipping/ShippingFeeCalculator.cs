using ShopFlow.Common;

namespace ShopFlow.Shipping;

public static class ShippingFeeCalculator
{
    public const decimal BaseFee = 30_000m;
    public const decimal PerExtraKg = 5_000m;

    // Carriers charge by max(actual weight, volumetric weight = L x W x H / 6000).
    public static decimal FeeFor(Product product)
    {
        var volumetric = product.LengthCm * product.WidthCm * product.HeightCm / 6000;
        var chargeable = Math.Max(product.WeightKg, volumetric);
        var extraKg = (decimal)Math.Ceiling(Math.Max(0, chargeable - 1));
        return BaseFee + extraKg * PerExtraKg;
    }
}
