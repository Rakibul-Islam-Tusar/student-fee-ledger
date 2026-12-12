using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Tests;

public sealed class ProgramCodeFormatterTests
{
    [Fact]
    public void Build_ReturnsAgreedPrefixBranchDateAndSerial()
    {
        var code = ProgramCodeFormatter.Build(
            "001",
            new DateOnly(2026, 12, 9),
            1001);

        Assert.Equal("PRG-001-091226-1001", code);
    }

    [Fact]
    public void Build_KeepsPrefixStableForParsing()
    {
        var date = new DateOnly(2026, 12, 9);
        var prefix = ProgramCodeFormatter.BuildPrefix("009", date);
        var code = ProgramCodeFormatter.Build("009", date, 1042);

        Assert.Equal("PRG-009-091226-", prefix);
        Assert.Equal(1042, ProgramCodeFormatter.ParseSerial(code, prefix));
    }

    [Fact]
    public void ParseSerial_ReturnsNullForDifferentPrefix()
    {
        var serial = ProgramCodeFormatter.ParseSerial(
            "PRG-002-091226-1001",
            "PRG-001-091226-");

        Assert.Null(serial);
    }

    [Fact]
    public void ParseSerial_ReturnsNullForMalformedSerial()
    {
        var serial = ProgramCodeFormatter.ParseSerial(
            "PRG-001-091226-ABCD",
            "PRG-001-091226-");

        Assert.Null(serial);
    }
}
