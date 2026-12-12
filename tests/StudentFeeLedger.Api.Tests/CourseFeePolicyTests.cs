using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Tests;

public sealed class CourseFeePolicyTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void EnsureAppendable_WithNoExistingFee_AllowsAnyEffectiveDate()
    {
        CourseFeePolicy.EnsureAppendable(null, Now);
    }

    [Fact]
    public void EnsureAppendable_WithLaterEffectiveDate_AllowsAppend()
    {
        CourseFeePolicy.EnsureAppendable(Now, Now.AddMinutes(1));
    }

    [Fact]
    public void EnsureAppendable_WithSameEffectiveDate_Throws()
    {
        Assert.Throws<InvalidOperationException>(
            () => CourseFeePolicy.EnsureAppendable(Now, Now));
    }

    [Fact]
    public void EnsureAppendable_WithEarlierEffectiveDate_Throws()
    {
        Assert.Throws<InvalidOperationException>(
            () => CourseFeePolicy.EnsureAppendable(Now, Now.AddDays(-1)));
    }

    [Fact]
    public void EnsureAppendable_WithMissingEffectiveDate_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => CourseFeePolicy.EnsureAppendable(Now, default));
    }

    [Fact]
    public void GetStatus_ForFutureFee_ReturnsScheduled()
    {
        var status = CourseFeePolicy.GetStatus(Now.AddHours(1), null, Now);

        Assert.Equal(CourseFeePolicy.StatusScheduled, status);
    }

    [Fact]
    public void GetStatus_ForOpenInterval_ReturnsCurrent()
    {
        var status = CourseFeePolicy.GetStatus(Now.AddDays(-1), null, Now);

        Assert.Equal(CourseFeePolicy.StatusCurrent, status);
    }

    [Fact]
    public void GetStatus_ForClosedIntervalAfterNow_ReturnsCurrent()
    {
        var status = CourseFeePolicy.GetStatus(
            Now.AddDays(-2),
            Now.AddDays(2),
            Now);

        Assert.Equal(CourseFeePolicy.StatusCurrent, status);
    }

    [Fact]
    public void GetStatus_ForClosedIntervalBeforeNow_ReturnsExpired()
    {
        var status = CourseFeePolicy.GetStatus(
            Now.AddDays(-3),
            Now.AddDays(-1),
            Now);

        Assert.Equal(CourseFeePolicy.StatusExpired, status);
    }
}
