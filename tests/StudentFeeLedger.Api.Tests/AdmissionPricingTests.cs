using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Tests;

public sealed class AdmissionPricingTests
{
    [Theory]
    [InlineData(4500, 12.5, 563)]
    [InlineData(4500, 10, 450)]
    [InlineData(100, 0.5, 1)]
    [InlineData(0, 75, 0)]
    [InlineData(100, 100, 100)]
    [InlineData(999, 0, 0)]
    public void CalculateDiscount_RoundsHalfUpToWholeTaka(
        long fee,
        double percent,
        long expected)
    {
        var discount = AdmissionPricing.CalculateDiscount(
            fee,
            (decimal)percent);

        Assert.Equal(expected, discount);
    }

    [Fact]
    public void CalculatePayable_SubtractsDiscountFromFee()
    {
        Assert.Equal(3937, AdmissionPricing.CalculatePayable(4500, 563));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void CalculateDiscount_RejectsOutOfRangePercent(double percent)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            AdmissionPricing.CalculateDiscount(100, (decimal)percent));
    }

    [Fact]
    public void CalculateDiscount_RejectsNegativeFee()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            AdmissionPricing.CalculateDiscount(-1, 10));
    }
}
