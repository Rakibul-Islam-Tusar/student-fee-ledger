using System.ComponentModel.DataAnnotations;
using StudentFeeLedger.Api.Models.DTOs;

namespace StudentFeeLedger.Api.Tests;

public sealed class PaymentRequestValidationTests
{
    [Fact]
    public void CreateRequest_WithValidValues_IsValid()
    {
        var request = new CreatePaymentRequest
        {
            Amount = 1000,
            BranchId = 1,
            ReceivedAt = DateTimeOffset.UtcNow,
            IdempotencyKey = "0e5c1a52-4f0a-4a4b-9f20-9ef0a6d5a1f2"
        };

        Assert.Empty(Validate(request));
    }

    [Fact]
    public void CreateRequest_WithoutReceivedAt_IsValid()
    {
        var request = new CreatePaymentRequest
        {
            Amount = 500,
            BranchId = 2
        };

        Assert.Empty(Validate(request));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CreateRequest_WithNonPositiveAmount_IsInvalid(long amount)
    {
        var request = new CreatePaymentRequest
        {
            Amount = amount,
            BranchId = 1
        };

        Assert.Contains(
            Validate(request),
            result => result.MemberNames.Contains(nameof(request.Amount)));
    }

    [Fact]
    public void CreateRequest_WithoutBranch_IsInvalid()
    {
        var request = new CreatePaymentRequest
        {
            Amount = 500,
            BranchId = 0
        };

        Assert.Contains(
            Validate(request),
            result => result.MemberNames.Contains(nameof(request.BranchId)));
    }

    [Fact]
    public void ReversalRequest_WithReason_IsValid()
    {
        var request = new CreatePaymentReversalRequest
        {
            Reason = "Wrong student selected."
        };

        Assert.Empty(Validate(request));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void ReversalRequest_WithoutReason_IsInvalid(string? reason)
    {
        var request = new CreatePaymentReversalRequest
        {
            Reason = reason!
        };

        Assert.Contains(
            Validate(request),
            result => result.MemberNames.Contains(nameof(request.Reason)));
    }

    [Fact]
    public void ReversalRequest_WithTooLongReason_IsInvalid()
    {
        var request = new CreatePaymentReversalRequest
        {
            Reason = new string('r', 1001)
        };

        Assert.Contains(
            Validate(request),
            result => result.MemberNames.Contains(nameof(request.Reason)));
    }

    [Fact]
    public void CreateRequest_WithTooLongIdempotencyKey_IsInvalid()
    {
        var request = new CreatePaymentRequest
        {
            Amount = 500,
            BranchId = 1,
            IdempotencyKey = new string('a', 101)
        };

        Assert.Contains(
            Validate(request),
            result => result.MemberNames.Contains(nameof(request.IdempotencyKey)));
    }

    private static List<ValidationResult> Validate(object request)
    {
        var context = new ValidationContext(request);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, context, results, validateAllProperties: true);
        return results;
    }
}
