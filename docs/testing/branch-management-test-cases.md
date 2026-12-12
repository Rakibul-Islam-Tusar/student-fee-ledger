# Branch Management Test Cases

**Module:** Branch Management  
**Requirements:** FR-BR-001 to FR-BR-006, BR-017, NFR-006, NFR-010  
**Status:** Prepared before completing the module

## Positive Tests

| ID | Scenario | Expected Result | Requirement |
|---|---|---|---|
| TC-BR-001 | Create a valid branch | HTTP 201; automatic three-digit code is returned | FR-BR-001/002 |
| TC-BR-002 | Create multiple branches | Codes are sequential and unique | FR-BR-002 |
| TC-BR-003 | List active branches | HTTP 200 with paged branch results | FR-BR-004 |
| TC-BR-004 | Get a branch by ID | HTTP 200 with branch details | FR-BR-001 |
| TC-BR-005 | Update branch name | HTTP 200; BranchId and BranchCode remain unchanged | FR-BR-006 |
| TC-BR-006 | Deactivate an unused branch | HTTP 200; branch remains historically available but inactive | FR-BR-001/006 |
| TC-BR-007 | Reactivate an inactive branch | HTTP 200; branch becomes active | FR-BR-001 |
| TC-BR-008 | Create branch with audit enabled | Branch and audit record commit atomically | NFR-010 |

## Negative and Validation Tests

| ID | Scenario | Expected Result | Requirement |
|---|---|---|---|
| TC-BR-009 | Empty branch name | HTTP 400 validation response | NFR-006 |
| TC-BR-010 | Branch name shorter than two characters | HTTP 400 validation response | NFR-006 |
| TC-BR-011 | Branch name longer than 200 characters | HTTP 400 validation response | NFR-006 |
| TC-BR-012 | Get a missing branch | HTTP 404 | NFR-006 |
| TC-BR-013 | Update a missing branch | HTTP 404 | NFR-006 |
| TC-BR-014 | Deactivate a missing branch | HTTP 404 | NFR-006 |
| TC-BR-015 | Attempt to modify BranchCode | Request is rejected or code remains unchanged | FR-BR-002 |
| TC-BR-016 | Attempt physical branch deletion | Operation is unavailable/rejected | FR-BR-006 |
| TC-BR-017 | Branch code range exhausted | HTTP 409; no partial write | FR-BR-002 |

## Database Integrity Tests

| ID | Scenario | Expected Result |
|---|---|---|
| TC-BR-018 | Insert duplicate BranchCode directly | Unique constraint rejects insert |
| TC-BR-019 | Create branch and audit write fails | Transaction rolls back branch and audit |
| TC-BR-020 | Update branch while related records exist | Existing foreign keys remain valid |
| TC-BR-021 | Deactivate branch with payment history | Historical references remain intact |

## Concurrency Tests

| ID | Scenario | Expected Result |
|---|---|---|
| TC-BR-022 | Two concurrent branch creations | No duplicate code; both committed branches have unique codes |
| TC-BR-023 | Concurrent create at code 999 boundary | At most one succeeds; no code above 999 |

## Frontend Tests

| ID | Scenario | Expected Result |
|---|---|---|
| TC-BR-024 | Open Branch Management page | List and create form render |
| TC-BR-025 | Submit valid branch form | Success message and list refresh |
| TC-BR-026 | Submit empty branch form | User-friendly validation appears |
| TC-BR-027 | Edit branch name | Updated name appears without changing code |
| TC-BR-028 | Deactivate branch | Confirmation is shown and status updates |
| TC-BR-029 | Activate branch | Active status updates |

## Traceability Completion Criteria

Branch Management is complete only when the relevant API, database behavior,
frontend workflow, audit behavior, and automated/integration tests pass.

## Current Execution Results

- Backend validation unit tests: 4 passed.
- Frontend Branch Management tests: 2 passed.
- Backend build: passed with 0 warnings and 0 errors.
- Frontend production build: passed.
- PostgreSQL API integration tests: pending a locally configured test
  connection string; no credential was available to the development process.
