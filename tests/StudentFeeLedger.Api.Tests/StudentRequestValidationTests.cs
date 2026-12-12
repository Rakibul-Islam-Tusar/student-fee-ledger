using System.ComponentModel.DataAnnotations;
using StudentFeeLedger.Api.Models.DTOs;

namespace StudentFeeLedger.Api.Tests;

public sealed class StudentRequestValidationTests
{
    [Theory]
    [InlineData("01712345678")]
    [InlineData("+8801712345678")]
    [InlineData("017-1234 5678")]
    public void Mobile_WithCommonFormats_IsValid(string mobile)
    {
        var request = new CreateStudentRequest
        {
            StudentName = "Rahim Uddin",
            Mobile = mobile
        };

        var results = Validate(request);

        Assert.Empty(results);
    }

    [Theory]
    [InlineData("abc123")]
    [InlineData("01712")]
    [InlineData("")]
    public void Mobile_WithInvalidFormat_IsInvalid(string mobile)
    {
        var request = new CreateStudentRequest
        {
            StudentName = "Rahim Uddin",
            Mobile = mobile
        };

        var results = Validate(request);

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(request.Mobile)));
    }

    [Fact]
    public void StudentName_WithOneCharacter_IsInvalid()
    {
        var request = new CreateStudentRequest
        {
            StudentName = "R",
            Mobile = "01712345678"
        };

        var results = Validate(request);

        Assert.Contains(
            results,
            result => result.MemberNames.Contains(nameof(request.StudentName)));
    }

    [Fact]
    public void Address_Over300Characters_IsInvalid()
    {
        var request = new CreateStudentRequest
        {
            StudentName = "Rahim Uddin",
            Mobile = "01712345678",
            Address = new string('x', 301)
        };

        var results = Validate(request);

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(request.Address)));
    }

    [Fact]
    public void UpdateRequest_WithValidValues_IsValid()
    {
        var request = new UpdateStudentRequest
        {
            StudentName = "Rahim Uddin",
            Mobile = "01712345678",
            Address = "Dhaka"
        };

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
