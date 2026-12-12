using System.ComponentModel.DataAnnotations;

namespace StudentFeeLedger.Api.Models.DTOs;

public sealed class CreateProgramRequest
{
    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string ProgramName { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int BranchId { get; set; }

    [Range(0, int.MaxValue)]
    public int SeatCapacity { get; set; }
}

public sealed class UpdateProgramRequest
{
    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string ProgramName { get; set; } = string.Empty;
}

public sealed record ProgramResponse(
    int ProgramId,
    string ProgramCode,
    string ProgramName,
    bool IsActive,
    int? PrimaryBranchId,
    string? PrimaryBranchCode,
    string? PrimaryBranchName,
    int SeatCapacity,
    int TotalSeatCapacity,
    int BranchCount,
    int CourseCount);

public sealed record ProgramBranchResponse(
    long BranchProgramId,
    int BranchId,
    string BranchCode,
    string BranchName,
    int SeatCapacity,
    bool IsActive);

public sealed class ProgramBranchAssignmentRequest
{
    [Range(1, int.MaxValue)]
    public int BranchId { get; set; }

    [Range(0, int.MaxValue)]
    public int SeatCapacity { get; set; }

    public bool IsActive { get; set; } = true;
}

public sealed class SaveProgramBranchesRequest
{
    [Required]
    public List<ProgramBranchAssignmentRequest> Branches { get; set; } = [];
}
