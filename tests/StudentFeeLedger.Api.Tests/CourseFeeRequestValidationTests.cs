using System.ComponentModel.DataAnnotations;
using StudentFeeLedger.Api.Models.DTOs;

namespace StudentFeeLedger.Api.Tests;

public sealed class CourseFeeRequestValidationTests
{
    [Fact]
    public void CreateFee_WithZeroAmountAndEffectiveDate_IsValid()
    {
        var request = new CreateCourseFeeRequest
        {
            FeeAmount = 0,
            EffectiveFrom = DateTimeOffset.UtcNow
        };

        var results = Validate(request);

        Assert.Empty(results);
    }

    [Fact]
    public void CreateFee_WithNegativeAmount_IsInvalid()
    {
        var request = new CreateCourseFeeRequest
        {
            FeeAmount = -1,
            EffectiveFrom = DateTimeOffset.UtcNow
        };

        var results = Validate(request);

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(request.FeeAmount)));
    }

    [Fact]
    public void CreateFee_WithPositiveAmount_IsValid()
    {
        var request = new CreateCourseFeeRequest
        {
            FeeAmount = 4500,
            EffectiveFrom = DateTimeOffset.UtcNow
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
