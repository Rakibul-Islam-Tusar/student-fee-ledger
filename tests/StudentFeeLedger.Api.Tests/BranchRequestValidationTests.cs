using System.ComponentModel.DataAnnotations;
using StudentFeeLedger.Api.Models.DTOs;

namespace StudentFeeLedger.Api.Tests;

public sealed class BranchRequestValidationTests
{
    [Fact]
    public void CreateRequest_WithValidName_IsValid()
    {
        var request = new CreateBranchRequest { BranchName = "Main Branch" };

        var results = Validate(request);

        Assert.Empty(results);
    }

    [Fact]
    public void CreateRequest_WithMissingName_IsInvalid()
    {
        var request = new CreateBranchRequest();

        var results = Validate(request);

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(request.BranchName)));
    }

    [Fact]
    public void CreateRequest_WithNameOver200Characters_IsInvalid()
    {
        var request = new CreateBranchRequest
        {
            BranchName = new string('x', 201)
        };

        var results = Validate(request);

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(request.BranchName)));
    }

    [Fact]
    public void UpdateRequest_WithValidName_IsValid()
    {
        var request = new UpdateBranchRequest { BranchName = "Updated Branch" };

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
