using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Tests;

public sealed class CourseCodeFormatterTests
{
    [Fact]
    public void Build_ReturnsPrefixDateAndSerial()
    {
        var code = CourseCodeFormatter.Build(new DateOnly(2026, 12, 9), 1001);

        Assert.Equal("CRS-091226-1001", code);
    }

    [Fact]
    public void Build_KeepsPrefixStableForParsing()
    {
        var date = new DateOnly(2026, 12, 9);
        var prefix = CourseCodeFormatter.BuildPrefix(date);
        var code = CourseCodeFormatter.Build(date, 1042);

        Assert.Equal("CRS-091226-", prefix);
        Assert.Equal(1042, CourseCodeFormatter.ParseSerial(code, prefix));
    }

    [Fact]
    public void ParseSerial_ReturnsNullForDifferentPrefix()
    {
        var serial = CourseCodeFormatter.ParseSerial(
            "CRS-101226-1001",
            "CRS-091226-");

        Assert.Null(serial);
    }

    [Fact]
    public void ParseSerial_ReturnsNullForMalformedSerial()
    {
        var serial = CourseCodeFormatter.ParseSerial(
            "CRS-091226-ABCD",
            "CRS-091226-");

        Assert.Null(serial);
    }
}
