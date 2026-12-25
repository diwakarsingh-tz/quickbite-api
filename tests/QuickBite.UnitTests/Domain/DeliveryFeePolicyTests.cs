using QuickBite.Domain.Orders;

namespace QuickBite.UnitTests.Domain;

public sealed class DeliveryFeePolicyTests
{
    [Theory]
    [InlineData(0, 40)]
    [InlineData(499.99, 40)]
    [InlineData(500, 0)]
    [InlineData(10_000, 0)]
    public void US10_Fee_is_charged_only_below_the_threshold(decimal subtotal, decimal expectedFee) =>
        Assert.Equal(expectedFee, TestData.DefaultFee.FeeFor(subtotal));

    [Theory]
    [InlineData(-1, 500)]
    [InlineData(40, -1)]
    [InlineData(40.001, 500)]
    public void US10_Invalid_configuration_is_rejected(decimal fee, decimal threshold) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new DeliveryFeePolicy(fee, threshold));
}
