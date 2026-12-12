using StudentFeeLedger.Api.Models.Entities;

namespace StudentFeeLedger.Api.Services;

/// <summary>
/// Archived admissions release their positive code (the live value becomes a
/// negative sentinel), so the original code is read from code history.
/// </summary>
public static class AdmissionCodeResolver
{
    public static int Resolve(Admission admission) =>
        admission.IsArchived
            ? admission.CodeHistory
                .Where(x => x.Status == "Archived")
                .OrderByDescending(x => x.ChangedAt)
                .Select(x => x.AdmissionCode)
                .FirstOrDefault()
            : admission.AdmissionCode;
}
