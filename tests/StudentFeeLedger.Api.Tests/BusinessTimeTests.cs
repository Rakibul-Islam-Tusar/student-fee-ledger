using StudentFeeLedger.Api.Models.Entities;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Tests;

public sealed class BusinessTimeTests
{
    [Fact]
    public void ToBusinessDate_UsesDhakaCalendarDate()
    {
        var lateUtc = new DateTimeOffset(2026, 12, 10, 19, 30, 0, TimeSpan.Zero);

        Assert.Equal(
            new DateOnly(2026, 12, 11),
            BusinessTime.ToBusinessDate(lateUtc));
    }

    [Fact]
    public void ToBusinessDate_KeepsSameDateBeforeMidnightUtc()
    {
        var eveningUtc = new DateTimeOffset(2026, 12, 10, 17, 59, 59, TimeSpan.Zero);

        Assert.Equal(
            new DateOnly(2026, 12, 10),
            BusinessTime.ToBusinessDate(eveningUtc));
    }
}
