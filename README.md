# Student Fee & Due Ledger

Student Fee & Due Ledger is a multi-branch student admission, fee, payment,
due, receipt, refund, reversal, and reporting system.

## Technology Stack

- Backend: ASP.NET Core Web API on .NET 10
- Frontend: React 18+ with TypeScript, Vite, and React Router
- Database: PostgreSQL
- Cache: Redis using selective Cache-Aside
- Backend architecture: Simple layered modular monolith
- Data access plan: EF Core and Dapper
- Business timezone: Asia/Dhaka
- API port: `8080`
- Frontend development port: `5173`
- PostgreSQL port: `5432`
- Redis port: `6379`

Docker is not used by this project. PostgreSQL runs natively on Windows and
Redis runs in Ubuntu on WSL 2.

## Project Structure

```text
docs/
src/
├── StudentFeeLedger.Api/
└── student-fee-ledger-web/
tests/
README.md
DECISIONS.md
.env.example
```

## Backend

Visual Studio solution:

```text
StudentFeeLedger.Api.sln
```

From `src/StudentFeeLedger.Api`:

```powershell
dotnet restore
dotnet build
dotnet run --urls http://localhost:8080
```

On startup the API automatically applies the checked-in EF Core migrations.
This creates missing tables and applies later schema changes. The PostgreSQL
database itself must exist first:

```powershell
psql -U postgres -c "CREATE DATABASE student_fee_ledger"
```

Set `ConnectionStrings__DefaultConnection` (or update local
`appsettings.json`) before starting the API. The first run applies
`InitialCreate` and the later migrations automatically. `EnsureCreated` is
not used because it bypasses migration history.

To run the PostgreSQL advisory-lock/transaction integration test against a
configured local database:

```powershell
$env:RUN_POSTGRES_INTEGRATION_TESTS = "true"
dotnet test tests/StudentFeeLedger.Api.Tests/StudentFeeLedger.Api.Tests.csproj
```

Health endpoint:

```text
GET http://localhost:8080/api/health
```

## Frontend

Visual Studio workspace solution:

```text
StudentFeeLedger.Web.sln
```

The Vite frontend is not a .NET project, so the solution opens the frontend
workspace in Visual Studio but does not build it with MSBuild. Run it from the
Visual Studio Terminal:

From `src/student-fee-ledger-web`:

```powershell
npm install
npm run dev
```

The Vite development server runs on port `5173`.

### Kendo UI for jQuery

The licensed Kendo UI for jQuery 2021 assets are vendored under
`public/vendor/kendo` and loaded from `index.html`:

- `jquery.min.js`
- `kendo.web.min.js`
- `kendo.default-v2.min.css`

The React adapter lives in `src/components/kendo/KendoGrid.tsx`. It owns only
the wrapper element, initializes the jQuery widget once, and destroys it during
cleanup. Branch, Program, Course, Student, Admission, and Payment Management use
it for sorting, filtering, grouping, column resizing/reordering, paging, search,
and Excel export.

Program codes follow the agreed shape `PRG-{BranchCode}-{DDMMYY}-{Serial}`, for
example `PRG-001-091226-1001`. Serials start at `1001` and increment per branch
per day; the unique database index remains the final guard. Course codes are
global because a course can belong to several programs, so they use
`CRS-{DDMMYY}-{Serial}`, for example `CRS-091226-1001`, with the same daily
serial and advisory-lock allocation.

Course fees are stored in `CourseFeeHistory` as whole Taka with an effective
date and time. Fee history is append-only: adding a fee closes the previous open
period, the new effective time must be later than the latest entry, and existing
admission snapshots are never rewritten. Endpoints:
`GET/POST /api/courses/{id}/fees` and `GET /api/courses/{id}/fees/current`.

Student codes use `STU-{DDMMYY}-{Serial}`, for example `STU-101226-1001`, with
the same daily serial and advisory-lock allocation. Mobile numbers are unique
across all branches, enforced by a database index plus a per-mobile advisory
lock. Endpoints: `GET/POST /api/students` and `GET/PUT /api/students/{id}`.

Admissions are created against an active Branch + Program assignment and one or
more active program courses. The applicable `CourseFeeHistory` row is
snapshotted into `AdmissionCourse` (`FeeSnapshot`, `CourseFeeHistoryId`), so
later fee changes never alter existing admissions. Discounts are 0–100% with two
decimal places and are rounded per course. Seat capacity is validated under a
per-branch-program advisory lock, and admission codes are allocated under a
global advisory lock with released codes reused. Endpoints:
`GET/POST /api/admissions`, `GET/PUT /api/admissions/{id}`,
`POST /api/admissions/{id}/post`, and `POST /api/admissions/{id}/archive`.

Payments are collected only against posted, non-archived admissions. Amounts are
positive whole Taka and cannot exceed the current outstanding due; an overpayment
is rejected with `422`. `receivedAt` defaults to the current time and cannot be
in the future. Receipts use `BBB + SSSSSSS` (exactly 10 digits), with a
continuous serial scoped by collection branch and allocated atomically inside
the payment transaction. `PaymentCode` is `PAY-{ReceiptNumber}`. An
optional `IdempotencyKey` makes retried submissions return the original payment
instead of issuing a second receipt. Posted payments are immutable, and due is
always derived as total payable minus valid posted payments. Endpoints:
`GET/POST /api/admissions/{id}/payments`, `GET /api/payments/{id}`, and
`POST /api/payments/{id}/reversal`.

## Configuration

Use `.env.example` as the configuration reference. Real credentials and
environment-specific values must not be committed.

## Current Scope

The backend exposes the approved persistence entities, `AppDbContext`, the
initial EF Core migration, and modules for Branch, Program, Course,
effective-dated Course Fee, Student, Admission, and Payment management, including
admission posting, fee/discount snapshots, seat reservation, unposted admission
archiving, partial payment collection, receipt generation, idempotent retries,
and due tracking. Refund, restoration, authentication, and remaining financial
workflows are still intentionally deferred. Redis is used as a short-lived
cache-aside store for collection reports and falls back to memory when no Redis
connection is configured.

The collection report endpoint is
`GET /api/branches/{branchId}/collections?date=YYYY-MM-DD`. It returns gross
payments, reversals by reversal date, and net collection using Bangladesh time.

The Dashboard endpoint is `GET /api/dashboard?days=7`. It provides active
entity counts, posted admission due/paid counts, total outstanding due, today’s
collection split between new admissions and previous dues, and day-wise
admission/payment totals for the dashboard charts.

On a fresh browser, the topbar branch selector starts at `All Branches` rather
than silently selecting the first branch. Read-only screens can therefore
show all branches. Payment collection and daily collection require an
explicit branch selection.

Student, course, admission and branch list data are read directly from
PostgreSQL; they are not stored in Redis. Redis is used only for the short-lived
daily collection report cache. API responses also disable browser/proxy caching,
so after a successful save the existing page reload reads the latest data from
PostgreSQL immediately.

## Test and manual verification guide

Run backend tests from the repository root:

```powershell
dotnet test tests/StudentFeeLedger.Api.Tests/StudentFeeLedger.Api.Tests.csproj
```

Run frontend build and tests:

```powershell
cd src/student-fee-ledger-web
cmd /c npm run build
cmd /c npm run test -- --run
```

For a fresh database check:

1. Create an empty `student_fee_ledger` PostgreSQL database.
2. Set the connection string and start the API.
3. Confirm `__EFMigrationsHistory` contains the migration rows.
4. Open the UI in a new/private browser window and confirm the topbar says
   `All Branches`.
5. Create a branch and confirm it is not selected automatically.
6. Select a branch, create and post an admission, then collect a payment.
7. Confirm payment collection is blocked until a branch is selected.
8. Reverse the payment once; a second reversal should return `409`.
9. Check the collection report for both the payment date and reversal date.

For PostgreSQL concurrency verification, set
`RUN_POSTGRES_INTEGRATION_TESTS=true` and run the backend test command. The
integration tests require a local PostgreSQL instance.

To inspect the migration without changing the database:

```powershell
dotnet ef migrations list
```

The database update step will be performed only after the migration review.
