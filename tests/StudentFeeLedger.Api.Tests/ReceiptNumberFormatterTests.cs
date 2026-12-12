using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Tests;

public sealed class ReceiptNumberFormatterTests
{
    [Fact]
    public void Build_ProducesTenDigitBranchSerialNumber()
    {
        var receipt = ReceiptNumberFormatter.Build(
            "001",
            1);

        Assert.Equal("0010000001", receipt);
        Assert.Equal(ReceiptNumberFormatter.Length, receipt.Length);
    }

    [Fact]
    public void Build_PadsSerialToSevenDigits()
    {
        var receipt = ReceiptNumberFormatter.Build(
            "007",
            42);

        Assert.Equal("0070000042", receipt);
    }

    [Fact]
    public void Build_AcceptsLastSerial()
    {
        var receipt = ReceiptNumberFormatter.Build(
            "999",
            ReceiptNumberFormatter.LastSerial);

        Assert.EndsWith("9999999", receipt);
        Assert.Equal(ReceiptNumberFormatter.Length, receipt.Length);
    }

    [Theory]
    [InlineData("01")]
    [InlineData("0001")]
    [InlineData("0A1")]
    [InlineData("")]
    public void Build_RejectsInvalidBranchCode(string branchCode)
    {
        Assert.Throws<ArgumentException>(() =>
            ReceiptNumberFormatter.Build(
                branchCode,
                1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
            [InlineData(10000000)]
    public void Build_RejectsSerialOutsideRange(int serial)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ReceiptNumberFormatter.Build(
                "001",
                serial));
    }

    [Fact]
    public void PaymentCode_IsDerivedFromImmutableReceipt()
    {
        Assert.Equal(
            "PAY-0010000001",
            PaymentCodeFormatter.Build("0010000001"));
    }
}
