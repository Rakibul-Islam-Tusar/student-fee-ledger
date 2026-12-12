using System.ComponentModel.DataAnnotations;
using StudentFeeLedger.Api.Models.DTOs;

namespace StudentFeeLedger.Api.Tests;

public sealed class ProgramRequestValidationTests
{
    [Fact]
    public void CreateRequest_WithValidValues_IsValid()
    {
        var request = new CreateProgramRequest
        {
            ProgramName = "Bachelor of Business Administration",
            BranchId = 1,
            SeatCapacity = 60
        };

        var results = Validate(request);

        Assert.Empty(results);
    }

    [Fact]
    public void CreateRequest_WithMissingName_IsInvalid()
    {
        var request = new CreateProgramRequest { BranchId = 1, SeatCapacity = 10 };

        var results = Validate(request);

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(request.ProgramName)));
    }

    [Fact]
    public void CreateRequest_WithMissingBranch_IsInvalid()
    {
        var request = new CreateProgramRequest
        {
            ProgramName = "Computer Science",
            SeatCapacity = 10
        };

        var results = Validate(request);

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(request.BranchId)));
    }

    [Fact]
    public void CreateRequest_WithNegativeSeatCapacity_IsInvalid()
    {
        var request = new CreateProgramRequest
        {
            ProgramName = "Computer Science",
            BranchId = 1,
            SeatCapacity = -1
        };

        var results = Validate(request);

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(request.SeatCapacity)));
    }

    [Fact]
    public void BranchAssignment_WithNegativeSeatCapacity_IsInvalid()
    {
        var request = new ProgramBranchAssignmentRequest
        {
            BranchId = 1,
            SeatCapacity = -5
        };

        var results = Validate(request);

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(request.SeatCapacity)));
    }

    [Fact]
    public void CourseAssignment_WithMissingCourse_IsInvalid()
    {
        var request = new ProgramCourseAssignmentRequest { CourseId = 0 };

        var results = Validate(request);

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(request.CourseId)));
    }

    private static List<ValidationResult> Validate(object request)
    {
        var context = new ValidationContext(request);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, context, results, validateAllProperties: true);
        return results;
    }
}
