namespace StudentFeeLedger.Api.Models.DTOs;

public sealed record DashboardDailyPoint(
    DateOnly Date,
    int AdmissionCount,
    long PaymentAmount);

public sealed record DashboardResponse(
    DateOnly AsOfDate,
    int ActiveStudentCount,
    int ActiveCourseCount,
    int ActiveProgramCount,
    int ActiveAdmissionCount,
    int DueAdmissionCount,
    int FullyPaidAdmissionCount,
    long TotalOutstandingDue,
    long TodayAdmissionCollection,
    long TodayPreviousDueCollection,
    long TodayTotalCollection,
    IReadOnlyList<DashboardDailyPoint> DailyPoints);
