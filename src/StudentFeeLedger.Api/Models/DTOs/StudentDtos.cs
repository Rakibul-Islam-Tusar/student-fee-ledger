using System.ComponentModel.DataAnnotations;

namespace StudentFeeLedger.Api.Models.DTOs;

public sealed class CreateStudentRequest
{
    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string StudentName { get; set; } = string.Empty;

    [Required]
    [StringLength(30, MinimumLength = 6)]
    [RegularExpression(
        @"^\+?[0-9][0-9 \-()]{5,28}$",
        ErrorMessage = "Mobile number may contain digits, spaces, +, -, and parentheses only.")]
    public string Mobile { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Address { get; set; }
}

public sealed class UpdateStudentRequest
{
    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string StudentName { get; set; } = string.Empty;

    [Required]
    [StringLength(30, MinimumLength = 6)]
    [RegularExpression(
        @"^\+?[0-9][0-9 \-()]{5,28}$",
        ErrorMessage = "Mobile number may contain digits, spaces, +, -, and parentheses only.")]
    public string Mobile { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Address { get; set; }
}

public sealed record StudentResponse(
    long StudentId,
    string StudentCode,
    string StudentName,
    string Mobile,
    string? Address,
    DateTimeOffset CreatedAt,
    int AdmissionCount,
    IReadOnlyList<string> Programs,
    long TotalPayable,
    long TotalPaid,
    long Due);
