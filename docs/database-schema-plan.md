# Database Schema Plan

This is the initial database design baseline for review. It follows the final
developer decisions and is intentionally limited to persistence structure.

## Main Relationships

- `Branch` + `Program` form `BranchProgram`, which owns seat capacity.
- `Program` + `Course` form `ProgramCourse`.
- `CourseFeeHistory` belongs directly to `Course` because fees are global by
  Course, not Branch or Program.
- `Admission` belongs to `Student` and `BranchProgram`.
- `AdmissionCourse` stores fee and discount snapshots.
- `Payment` belongs to `Admission` and records its collection `Branch`.
- `PaymentReversal` is one-to-one with `Payment`.
- `Refund` belongs to `Admission`; `RefundAllocation` links it to source
  payments.
- `ReceiptCounter` is scoped by collection Branch and payment date.
- `AdmissionCodeHistory` preserves global code reuse and restoration history.
- `AuditLog` stores traceability without an authenticated actor.

## Initial Integrity Constraints

- Unique BranchCode, ProgramCode, CourseCode, StudentCode, Mobile,
  ReceiptNumber, and active AdmissionCode.
- Unique Branch + Program and Program + Course associations.
- One PaymentReversal per Payment.
- Receipt counter unique by Branch + PaymentDate.
- Effective fee history belongs to Course.
- Monetary amounts use whole-Taka `bigint` values.
- Discount percentage uses numeric precision `(5,2)`.

Concurrency-sensitive locking and partial unique indexes will be completed in
the migration/SQL phase. No business workflow is implemented in this phase.
