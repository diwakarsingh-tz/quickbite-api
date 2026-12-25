using QuickBite.Domain.Common;

namespace QuickBite.Domain.Orders;

/// <summary>US-10 AC8: a fixed fee below the free-delivery threshold, free from the threshold upwards.</summary>
public sealed class DeliveryFeePolicy
{
    public DeliveryFeePolicy(decimal fee, decimal freeDeliveryThreshold)
    {
        if (fee < 0 || !Money.HasValidScale(fee))
        {
            throw new ArgumentOutOfRangeException(nameof(fee), fee, "Delivery fee must be a non-negative amount with at most 2 decimal places.");
        }

        if (freeDeliveryThreshold < 0 || !Money.HasValidScale(freeDeliveryThreshold))
        {
            throw new ArgumentOutOfRangeException(nameof(freeDeliveryThreshold), freeDeliveryThreshold, "Threshold must be a non-negative amount with at most 2 decimal places.");
        }

        Fee = fee;
        FreeDeliveryThreshold = freeDeliveryThreshold;
    }

    public decimal Fee { get; }

    public decimal FreeDeliveryThreshold { get; }

    public decimal FeeFor(decimal subtotal) => subtotal < FreeDeliveryThreshold ? Fee : 0m;
}
