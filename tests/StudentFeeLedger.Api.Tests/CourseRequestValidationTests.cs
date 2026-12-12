using System.ComponentModel.DataAnnotations;
using StudentFeeLedger.Api.Models.DTOs;

namespace StudentFeeLedger.Api.Tests;

public sealed class CourseRequestValidationTests
{
    [Fact]
    public void CreateRequest_WithValidName_IsValid()
    {
        var request = new CreateCourseRequest { CourseName = "Financial Accounting" };

        var results = Validate(request);

        Assert.Empty(results);
    }

    [Fact]
    public void CreateRequest_WithMissingName_IsInvalid()
    {
        var request = new CreateCourseRequest();

        var results = Validate(request);

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(request.CourseName)));
    }

    [Fact]
    public void CreateRequest_WithNameOver200Characters_IsInvalid()
    {
        var request = new CreateCourseRequest
        {
            CourseName = new string('x', 201)
        };

        var results = Validate(request);

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(request.CourseName)));
    }

    [Fact]
    public void UpdateRequest_WithValidName_IsValid()
    {
        var request = new UpdateCourseRequest { CourseName = "Updated Course" };

        var results = Validate(request);

        Assert.Empty(results);
    }

    private static List<ValidationResult> Validate(object request)
    {
        var context = new ValidationContext(request);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, context, results, validateAllProperties: true);
        return results;
    }
}
