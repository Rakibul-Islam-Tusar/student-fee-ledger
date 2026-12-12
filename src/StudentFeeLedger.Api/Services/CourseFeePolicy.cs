namespace StudentFeeLedger.Api.Services;

/// <summary>
/// Effective-dated course fee rules. Fee history is append-only: adding a fee
/// closes the previous open interval at the new effective time, so the
/// timeline never overlaps and existing admission snapshots stay untouched.
/// </summary>
public static class CourseFeePolicy
{
    public const string StatusScheduled = "Scheduled";
    public const string StatusCurrent = "Current";
    public const string StatusExpired = "Expired";

    public static void EnsureAppendable(
        DateTimeOffset? latestEffectiveFrom,
        DateTimeOffset newEffectiveFrom)
    {
        if (newEffectiveFrom == default)
        {
            throw new ArgumentException("Effective date and time is required.");
        }

        if (latestEffectiveFrom.HasValue &&
            newEffectiveFrom <= latestEffectiveFrom.Value)
        {
            throw new InvalidOperationException(
                "A fee with the same or a later effective date already exists. " +
                "Choose a later effective date.");
        }
    }

    public static string GetStatus(
        DateTimeOffset effectiveFrom,
        DateTimeOffset? effectiveTo,
        DateTimeOffset now)
    {
        if (effectiveFrom > now)
        {
            return StatusScheduled;
        }

        if (effectiveTo.HasValue && effectiveTo.Value <= now)
        {
            return StatusExpired;
        }

        return StatusCurrent;
    }
}
