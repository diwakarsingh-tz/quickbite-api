namespace QuickBite.Application.Orders;

/// <summary>
/// US-10 AC8: the delivery fee and free-delivery threshold come from configuration ("DeliveryFee"
/// section), so they change without a code change. Missing or invalid values fail at startup.
/// </summary>
public sealed class DeliveryFeeOptions
{
    public const string SectionName = "DeliveryFee";

    public decimal? Amount { get; init; }

    public decimal? FreeDeliveryThreshold { get; init; }
}
