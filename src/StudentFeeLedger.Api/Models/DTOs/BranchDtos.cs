using System.ComponentModel.DataAnnotations;

namespace StudentFeeLedger.Api.Models.DTOs;

public sealed class CreateBranchRequest
{
    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string BranchName { get; set; } = string.Empty;
}

public sealed class UpdateBranchRequest
{
    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string BranchName { get; set; } = string.Empty;
}

public sealed record BranchResponse(
    int BranchId,
    string BranchCode,
    string BranchName,
    bool IsActive);

public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount);
