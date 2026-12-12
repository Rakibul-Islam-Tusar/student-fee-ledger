namespace StudentFeeLedger.Api.Services;

/// <summary>
/// Builds course codes in the shape CRS-DDMMYY-Serial, for example
/// CRS-091226-1001. Course codes are global (a course can belong to several
/// programs), so they do not embed a branch or program code.
/// </summary>
public static class CourseCodeFormatter
{
    public const string Prefix = "CRS";
    public const int FirstSerial = 1001;
    public const int LastSerial = 9999;

    public static string Build(DateOnly date, int serial) =>
        $"{Prefix}-{date:ddMMyy}-{serial:D4}";

    public static string BuildPrefix(DateOnly date) =>
        $"{Prefix}-{date:ddMMyy}-";

    public static int? ParseSerial(string courseCode, string prefix)
    {
        if (!courseCode.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var serialPart = courseCode[prefix.Length..];
        return int.TryParse(serialPart, out var serial) ? serial : null;
    }
}
