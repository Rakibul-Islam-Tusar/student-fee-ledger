using System.ComponentModel.DataAnnotations;
using StudentFeeLedger.Api.Models.DTOs;

namespace StudentFeeLedger.Api.Tests;

public sealed class AdmissionRequestValidationTests
{
    [Fact]
    public void CreateRequest_WithValidValues_IsValid()
    {
        var request = new CreateAdmissionRequest
        {
            StudentId = 1,
            BranchId = 1,
            ProgramId = 1,
            Courses =
            [
                new AdmissionCourseRequest { CourseId = 1, DiscountPercent = 10.25m }
            ]
        };

        Assert.Empty(Validate(request));
        Assert.Empty(Validate(request.Courses[0]));
    }

    [Fact]
    public void Course_WithDiscountAbove100_IsInvalid()
    {
        var course = new AdmissionCourseRequest
        {
            CourseId = 1,
            DiscountPercent = 100.01m
        };

        Assert.Contains(
            Validate(course),
            result => result.MemberNames.Contains(nameof(course.DiscountPercent)));
    }

    [Fact]
    public void Course_WithNegativeDiscount_IsInvalid()
    {
        var course = new AdmissionCourseRequest
        {
            CourseId = 1,
            DiscountPercent = -0.01m
        };

        Assert.Contains(
            Validate(course),
            result => result.MemberNames.Contains(nameof(course.DiscountPercent)));
    }

    [Fact]
    public void CreateRequest_WithoutStudent_IsInvalid()
    {
        var request = new CreateAdmissionRequest
        {
            StudentId = 0,
            BranchId = 1,
            ProgramId = 1,
            Courses =
            [
                new AdmissionCourseRequest { CourseId = 1, DiscountPercent = 0 }
            ]
        };

        Assert.Contains(
            Validate(request),
            result => result.MemberNames.Contains(nameof(request.StudentId)));
    }

    [Fact]
    public void UpdateRequest_WithValidValues_IsValid()
    {
        var request = new UpdateAdmissionRequest
        {
            StudentId = 1,
            BranchId = 1,
            ProgramId = 1,
            Courses =
            [
                new AdmissionCourseRequest { CourseId = 2, DiscountPercent = 0 }
            ]
        };

        Assert.Empty(Validate(request));
    }

    private static List<ValidationResult> Validate(object request)
    {
        var context = new ValidationContext(request);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, context, results, validateAllProperties: true);
        return results;
    }
}
