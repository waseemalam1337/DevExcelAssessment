# Leave Management System — Full Stack

HR Leave Management module: **ASP.NET Core 8** backend + **Angular** frontend.

## Repository Layout

```
E:\New folder (9)\
├── LeaveManagementSystem\     # Backend API (this folder)
└── leave-management-ui\       # Angular frontend
```

## Tech Stack

| Layer | Stack |
|-------|-------|
| Backend | .NET 8, ASP.NET Core Web API, EF Core 8 Code First, SQL Server |
| Frontend | Angular 21 standalone, PrimeNG, RxJS, HttpClient |
| Database | SQL Server (see connection string below) |

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- SQL Server or LocalDB
- [Node.js](https://nodejs.org/) 20+ (for frontend)

---

## Backend Setup

1. **Restore packages**

```bash
cd "E:\New folder (9)\LeaveManagementSystem"
dotnet restore
```

2. **Configure connection string**

Edit `LeaveManagementSystem/appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=YOUR_SERVER;Database=LeaveManagementDb_Net8;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
}
```

3. **Apply migrations**

```bash
dotnet ef database update --project LeaveDbContext --startup-project LeaveManagementSystem
```

Migrations also run automatically on API startup.

4. **Run the API**

```bash
dotnet run --project LeaveManagementSystem --launch-profile http
```

| URL | Address |
|-----|---------|
| HTTP API | `http://localhost:5100/api` |
| Swagger | `http://localhost:5100/swagger` |
| HTTPS (optional) | `https://localhost:7100` |

> **Tip:** Run only one API instance at a time. If port 5100 is in use: `taskkill /IM LeaveManagementSystem.exe /F`

---

## Frontend Setup

```bash
cd "E:\New folder (9)\leave-management-ui"
npm install
ng serve
```

Open **http://localhost:4200**

See `leave-management-ui/README.md` for route details.

---

## API Base URL

```
http://localhost:5100/api
```

All JSON responses use this envelope:

```json
{
  "success": true,
  "message": "...",
  "data": { },
  "error": null
}
```

---

## Sample Requests

### Create employee (seeds leave balances for all types)

```http
POST /api/Employee
Content-Type: application/json

{
  "employeeCode": "EMP001",
  "fullName": "Jane Doe",
  "email": "jane.doe@company.com",
  "department": "Engineering",
  "hireDate": "2024-01-15",
  "isActive": true
}
```

### Get leave balances

```http
GET /api/leavebalances/1
```

### Calculate working days

```http
POST /api/leaverequests/calculate-days
Content-Type: application/json

{
  "startDate": "2026-06-16",
  "endDate": "2026-06-20"
}
```

### Submit leave request

```http
POST /api/leaverequests
Content-Type: application/json

{
  "employeeId": 1,
  "leaveTypeId": 1,
  "startDate": "2026-07-01",
  "endDate": "2026-07-05",
  "reason": "Family vacation"
}
```

`daysRequested` is optional — the API auto-calculates working days (weekends excluded).

### Approve leave request

```http
PUT /api/leaverequests/1/approve
```

### Reject with comment

```http
PUT /api/leaverequests/1/reject
Content-Type: application/json

{
  "rejectionReason": "Insufficient staffing during that period"
}
```

### Bulk approve

```http
PUT /api/leaverequests/bulk-approve
Content-Type: application/json

{
  "ids": [1, 2, 3]
}
```

### Filter leave requests

```http
GET /api/leaverequests?status=Pending&leaveTypeId=1&startDateFrom=2026-01-01&sortBy=startDate&sortDescending=true
```

### Export CSV

```http
GET /api/leaverequests/export?status=Approved
```

### Create settlement (manual balance adjustment)

```http
POST /api/settlements
Content-Type: application/json

{
  "employeeId": 1,
  "leaveTypeId": 1,
  "adjustmentDays": 5,
  "remarks": "Annual vacation carry-over reset"
}
```

### Create leave type (seeds balances for all existing employees)

```http
POST /api/LeaveType
Content-Type: application/json

{
  "name": "Paternity Leave",
  "defaultDays": 14,
  "isAccrued": false,
  "accrualRatePerMonth": 0
}
```

---

## Features Implemented

| Feature | Description |
|---------|-------------|
| Code First EF Core | Migrations, FK constraints, seeded leave types |
| Validation | Start ≤ end, sufficient balance (incl. pending), overlap detection (pending + approved) |
| Auto-calculation | Working days excluding weekends |
| Balance tracking | Deduct on approve; rollback on cancel/reject |
| Accrued leave | Monthly accrual from hire date for `IsAccrued` types |
| Settlements | Manual balance adjustments + in-memory history log |
| Bulk actions | Approve/reject multiple requests |
| CSV export | Filterable leave request export |
| Swagger | Enabled with API descriptions |
| CORS | Configured for `http://localhost:4200` |

## Seeded Leave Types

| Id | Name | Default Days | Accrued | Rate/Month |
|----|------|--------------|---------|------------|
| 1 | Annual Leave | 20 | Yes | 1.67 |
| 2 | Sick Leave | 10 | No | — |
| 3 | Casual Leave | 5 | No | — |
| 4 | Maternity Leave | 90 | No | — |

## Database Migrations

SQL Server migrations are in `LeaveDbContext/Migrations/`:

- `20260616160213_InitialCreate`
- `20260616163131_AddEmployeeExtendedFields`

Apply with:

```bash
dotnet ef database update --project LeaveDbContext --startup-project LeaveManagementSystem
```

## Notes

- No authentication (single-user demo as per requirements).
- HTTPS redirection is disabled in Development to avoid CORS issues with the Angular app.
- Settlement history at `GET /api/settlements/history` is stored in memory for demo purposes.
