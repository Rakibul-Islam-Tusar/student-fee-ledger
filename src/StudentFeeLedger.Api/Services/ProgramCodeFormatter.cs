namespace StudentFeeLedger.Api.Services;

/// <summary>
/// Builds program codes in the agreed shape PRG-BranchCode-DDMMYY-Serial,
/// for example PRG-001-091226-1001. Serials start at 1001 and increment per
/// branch per day.
/// </summary>
public static class ProgramCodeFormatter
{
    public const string Prefix = "PRG";
    public const int FirstSerial = 1001;
    public const int LastSerial = 9999;

    public static string Build(string branchCode, DateOnly date, int serial) =>
        $"{Prefix}-{branchCode}-{date:ddMMyy}-{serial:D4}";

    public static string BuildPrefix(string branchCode, DateOnly date) =>
        $"{Prefix}-{branchCode}-{date:ddMMyy}-";

    public static int? ParseSerial(string programCode, string prefix)
    {
        if (!programCode.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var serialPart = programCode[prefix.Length..];
        return int.TryParse(serialPart, out var serial) ? serial : null;
    }
}
