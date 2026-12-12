using System.ComponentModel.DataAnnotations;

namespace StudentFeeLedger.Api.Models.DTOs;

public sealed class CreateCourseRequest
{
    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string CourseName { get; set; } = string.Empty;
}

public sealed class UpdateCourseRequest
{
    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string CourseName { get; set; } = string.Empty;
}

public sealed record CourseResponse(
    int CourseId,
    string CourseCode,
    string CourseName,
    bool IsActive,
    int ProgramCount,
    long? CurrentFeeAmount);

public sealed record ProgramCourseResponse(
    int ProgramCourseId,
    int CourseId,
    string CourseCode,
    string CourseName,
    bool IsActive);

public sealed class ProgramCourseAssignmentRequest
{
    [Range(1, int.MaxValue)]
    public int CourseId { get; set; }

    public bool IsActive { get; set; } = true;
}

public sealed class SaveProgramCoursesRequest
{
    [Required]
    public List<ProgramCourseAssignmentRequest> Courses { get; set; } = [];
}
