# AttendanceSystem

AttendanceSystem is a web-based employee attendance and leave management system. It provides an administrator interface for managing employees and attendance operations, and an employee interface for recording attendance and managing leave requests.

## Main Features

### Administrator
- Manage employee accounts and employee details.
- Activate or deactivate employee accounts and reset employee passwords.
- View attendance records and correct attendance entries.
- Review leave requests and approve or reject them.
- View and adjust employee leave balances.
- Configure work schedules, working hours, and attendance windows.
- Manage public holidays, including adding, editing, deleting, importing, and generating Turkish public holidays.
- View attendance, missing-attendance, and overtime reports.
- Export displayed report data to Excel.
- Browse employee, attendance, and leave lists using pagination.

### Employee
- Sign in to the employee interface.
- Record check-in and check-out.
- View personal attendance history.
- Submit and track leave requests, and cancel requests when cancellation is permitted.
- View leave balance information.
- Change the account password.

## Technology

- **Backend:** C#, .NET 8, ASP.NET Core Web API
- **Data access:** Entity Framework Core
- **Database:** Microsoft SQL Server
- **Authentication:** JWT access and refresh tokens
- **Frontend:** React, JavaScript, Vite, CSS
- **API documentation:** Swagger / OpenAPI
- **Testing:** xUnit, ASP.NET Core integration tests, Testcontainers

## Project Structure

The solution is organized into separate backend layers and a frontend application:

```text
AttendanceSystem/
├── Attendance.Api/                 # ASP.NET Core API and controllers
├── Attendance.Application/        # Application services and contracts
├── Attendance.Domain/              # Domain models and business rules
├── Attendance.Infrastructure/     # EF Core, database and repositories
├── Attendance.Tests.Integration/  # API and database integration tests
├── Attendance.Tests.Unit/          # Unit tests
└── Frontend/                       # React + Vite application
```

## Requirements

Install the following before running the project:

- .NET 8 SDK
- Node.js and npm
- Microsoft SQL Server (for example, SQL Server Express)
- Docker Desktop (required by the integration tests that use Testcontainers)

## Configuration

### 1. Database connection

The default connection string is in `Attendance.Api/appsettings.json` under:

```text
ConnectionStrings:DefaultConnection
```

Update it to match your local SQL Server instance. Alternatively, configure it with .NET User Secrets:

```powershell
dotnet user-secrets init --project Attendance.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "YOUR_SQL_SERVER_CONNECTION_STRING" --project Attendance.Api
```

### 2. JWT signing key

Set a strong local development signing key:

```powershell
dotnet user-secrets set "Jwt:Key" "YOUR_STRONG_DEVELOPMENT_SIGNING_KEY" --project Attendance.Api
```

Do not commit real secrets or production credentials to source control.

## Run the Project

Run the commands from the repository root unless a different directory is shown.

### 1. Apply database migrations

```powershell
dotnet ef database update --project Attendance.Infrastructure --startup-project Attendance.Api
```

### 2. Start the backend API

The included HTTP launch profile uses port `5184`:

```powershell
dotnet run --project Attendance.Api -p:CustomAfterMicrosoftCommonTargets=
```

Useful local endpoints:

- API health check: `http://localhost:5184/health`
- Swagger UI (Development environment): `http://localhost:5184/swagger`

The HTTPS launch profile uses port `7240`.

### 3. Start the frontend

Open a second terminal:

```powershell
cd Frontend
npm install
```

Create `Frontend/.env` with the API base URL:

```env
VITE_API_BASE_URL=http://localhost:5184
```

Then start the frontend:

```powershell
npm run dev
```

Vite prints the local frontend URL in the terminal (normally `http://localhost:5173`).

To create a production frontend build:

```powershell
npm run build
```

## Local Development Admin Account

The project includes a development seed that creates an initial administrator account. The seed is deliberately restricted to the **Development** environment and runs only when the environment variable `ATTENDANCE_SEED_ENABLED` is set to the exact value `true`.

**Local Development demo credentials**

| Field | Value |
|---|---|
| Email | `admin@attendancesystem.local` |
| Password | `Admin123!` |

To enable the seed in PowerShell and start the API:

```powershell
$env:ATTENDANCE_SEED_ENABLED="true"
dotnet run --project Attendance.Api -p:CustomAfterMicrosoftCommonTargets=
```

After the initial seed has completed successfully, stop the API, disable the seed flag in that terminal, and start the API again:

```powershell
Remove-Item Env:ATTENDANCE_SEED_ENABLED
dotnet run --project Attendance.Api -p:CustomAfterMicrosoftCommonTargets=
```

The administrator account remains in the database after the seed flag is removed. Do not enable development seeding in production. These demo credentials are for local evaluation only; change or remove them before any real deployment.

The seed also inserts sample schedule and attendance-window settings. They are development defaults, not a statement of the organization's work calendar. Review and configure the schedule and attendance settings in the administrator interface to match the organization's actual rules.

## Tests

Run the test suites from the repository root:

```powershell
dotnet test
```

The integration tests use Testcontainers and require Docker Desktop to be available.

## API Overview

The API includes endpoints for the following areas:

| Area | Endpoint examples |
|---|---|
| Authentication | `/auth/login`, `/auth/refresh` |
| Employee self-service | `/me`, `/me/attendance`, `/me/leaves` |
| Employee attendance actions | `/me/check-in`, `/me/check-out` |
| Administrator employee and attendance management | `/admin/employees`, `/admin/attendance` |
| Leave management | `/me/leaves`, `/admin/leaves` |
| Reports | `/admin/reports/attendance`, `/admin/reports/missing`, `/admin/reports/overtime` |
| Work and attendance settings | `/admin/work-schedule`, `/admin/attendance-window`, `/admin/settings` |
| Holiday management | `/admin/holidays` |
| Health check | `/health` |

For request and response details, use the Swagger UI while the API is running in the Development environment.

## Security Notes

- The administrator credentials above are seeded development credentials, not production credentials.
- Keep JWT signing keys and database credentials out of the repository.
- Do not enable `ATTENDANCE_SEED_ENABLED` outside local Development.
- Configure employee schedules, holidays, and attendance windows according to the organization's policies before using the system operationally.
