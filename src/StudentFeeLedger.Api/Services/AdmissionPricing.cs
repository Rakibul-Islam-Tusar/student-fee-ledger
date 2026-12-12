namespace StudentFeeLedger.Api.Services;

/// <summary>
/// Whole-Taka admission pricing. Discount is calculated per course and rounded
/// once with exact .5 rounding upward, as approved in DECISIONS.md.
/// </summary>
public static class AdmissionPricing
{
    public static long CalculateDiscount(long feeAmount, decimal discountPercent)
    {
        if (feeAmount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(feeAmount));
        }

        if (discountPercent < 0 || discountPercent > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(discountPercent));
        }

        var rawDiscount = feeAmount * discountPercent / 100m;
        return (long)decimal.Round(rawDiscount, 0, MidpointRounding.AwayFromZero);
    }

    public static long CalculatePayable(long feeAmount, long discountAmount) =>
        feeAmount - discountAmount;
}
