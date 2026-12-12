namespace StudentFeeLedger.Api.Services;

public static class CollectionCacheKeys
{
    public static string For(int branchId, DateOnly date) =>
        $"collections:{branchId}:{date:yyyy-MM-dd}";
}
