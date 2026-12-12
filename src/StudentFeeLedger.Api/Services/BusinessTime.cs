namespace StudentFeeLedger.Api.Services;

/// <summary>
/// Business dates (receipt serials, daily reports) follow Asia/Dhaka even when
/// the server runs in UTC.
/// </summary>
public static class BusinessTime
{
    private static readonly TimeZoneInfo Zone = ResolveZone();

    public static DateOnly ToBusinessDate(DateTimeOffset value) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(value, Zone).DateTime);

    private static TimeZoneInfo ResolveZone()
    {
        foreach (var id in new[] { "Asia/Dhaka", "Bangladesh Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.CreateCustomTimeZone(
            "Asia/Dhaka",
            TimeSpan.FromHours(6),
            "Bangladesh Standard Time",
            "Bangladesh Standard Time");
    }
}
