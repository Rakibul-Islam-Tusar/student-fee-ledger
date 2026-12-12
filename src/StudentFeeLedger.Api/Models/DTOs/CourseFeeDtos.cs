using System.ComponentModel.DataAnnotations;

namespace StudentFeeLedger.Api.Models.DTOs;

public sealed class CreateCourseFeeRequest
{
    [Range(typeof(long), "0", "9223372036854775807")]
    public long FeeAmount { get; set; }

    public DateTimeOffset EffectiveFrom { get; set; }
}

public sealed record CourseFeeResponse(
    long CourseFeeHistoryId,
    int CourseId,
    string CourseCode,
    string CourseName,
    long FeeAmount,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo,
    string Status);

public sealed record CurrentCourseFeeResponse(
    int CourseId,
    long? CourseFeeHistoryId,
    long? FeeAmount,
    DateTimeOffset? EffectiveFrom,
    DateTimeOffset? EffectiveTo);
