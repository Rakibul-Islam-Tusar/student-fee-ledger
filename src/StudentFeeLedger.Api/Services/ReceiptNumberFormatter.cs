namespace StudentFeeLedger.Api.Services;

/// <summary>
/// Builds the immutable 10-digit receipt number: BBB + SSSSSSS, where BBB is
/// the collection branch code and the seven-digit serial is allocated
/// sequentially per branch.
/// </summary>
public static class ReceiptNumberFormatter
{
    public const int FirstSerial = 1;
    public const int LastSerial = 9999999;
    public const int Length = 10;

    public static string Build(string branchCode, int serial)
    {
        if (branchCode.Length != 3 || !branchCode.All(char.IsAsciiDigit))
        {
            throw new ArgumentException(
                "Receipt branch code must be exactly three digits.",
                nameof(branchCode));
        }

        if (serial < FirstSerial || serial > LastSerial)
        {
            throw new ArgumentOutOfRangeException(
                nameof(serial),
                $"Receipt serial must be between {FirstSerial} and {LastSerial}.");
        }

        return $"{branchCode}{serial:D7}";
    }
}

/// <summary>
/// Payment codes are derived from the immutable receipt number so financial
/// references are never reused or reallocated.
/// </summary>
public static class PaymentCodeFormatter
{
    public const string Prefix = "PAY-";

    public static string Build(string receiptNumber) => $"{Prefix}{receiptNumber}";
}
