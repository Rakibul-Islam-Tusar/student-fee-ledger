using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Tests;

public sealed class StudentCodeFormatterTests
{
    [Fact]
    public void Build_ReturnsPrefixDateAndSerial()
    {
        var code = StudentCodeFormatter.Build(new DateOnly(2026, 12, 10), 1001);

        Assert.Equal("STU-101226-1001", code);
    }

    [Fact]
    public void BuildPrefix_MatchesBuildOutputForParsing()
    {
        var date = new DateOnly(2026, 12, 10);
        var prefix = StudentCodeFormatter.BuildPrefix(date);
        var code = StudentCodeFormatter.Build(date, 1015);

        Assert.Equal("STU-101226-", prefix);
        Assert.Equal(1015, StudentCodeFormatter.ParseSerial(code, prefix));
    }

    [Fact]
    public void ParseSerial_ReturnsNullForDifferentPrefix()
    {
        var serial = StudentCodeFormatter.ParseSerial(
            "STU-111226-1001",
            "STU-101226-");

        Assert.Null(serial);
    }

    [Fact]
    public void ParseSerial_ReturnsNullForMalformedSerial()
    {
        var serial = StudentCodeFormatter.ParseSerial(
            "STU-101226-ABCD",
            "STU-101226-");

        Assert.Null(serial);
    }
}
