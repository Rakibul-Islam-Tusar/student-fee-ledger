namespace StudentFeeLedger.Api.Services;

/// <summary>
/// Builds student codes in the shape STU-DDMMYY-Serial, for example
/// STU-091226-1001. Serials start at 1001 and increment per day; the unique
/// database index remains the final guard.
/// </summary>
public static class StudentCodeFormatter
{
    public const string Prefix = "STU";
    public const int FirstSerial = 1001;
    public const int LastSerial = 9999;

    public static string Build(DateOnly date, int serial) =>
        $"{Prefix}-{date:ddMMyy}-{serial:D4}";

    public static string BuildPrefix(DateOnly date) =>
        $"{Prefix}-{date:ddMMyy}-";

    public static int? ParseSerial(string studentCode, string prefix)
    {
        if (!studentCode.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var serialPart = studentCode[prefix.Length..];
        return int.TryParse(serialPart, out var serial) ? serial : null;
    }
}
