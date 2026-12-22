# AttendanceSystem

## About the Project

AttendanceSystem is an employee attendance and leave management system developed using C# and .NET 8.

The main purpose of this project is to make it easier for companies to manage employee attendance, working hours, holidays, leave requests, and reports.

This project focuses on backend development and RESTful API design.

## Features

- Employee management
- JWT authentication and role-based authorization
- Employee check-in and check-out
- Attendance history
- Work schedule management
- Turkish public holiday management
- Leave requests and approval
- Leave balance tracking
- Overtime and attendance reports
- API validation and error handling
- Pagination for admin list endpoints

## Technologies Used

- C#
- .NET 8
- ASP.NET Core Web API
- Entity Framework Core
- SQL Server
- JWT
- Swagger / OpenAPI
- xUnit
- Testcontainers
- Git and GitHub

## Project Structure

The project uses a layered architecture and consists of six projects:

```text
AttendanceSystem/
│
├── Attendance.Api/
├── Attendance.Application/
├── Attendance.Domain/
├── Attendance.Infrastructure/
├── Attendance.Tests.Integration/
├── Attendance.Tests.Unit/
│
├── AttendanceSystem.sln
├── global.json
└── README.md
```

**Project responsibilities:**

- **Attendance.Api:** Handles API endpoints and HTTP requests.
- **Attendance.Application:** Contains application services and business logic.
- **Attendance.Domain:** Contains entities and enums.
- **Attendance.Infrastructure:** Handles database operations and infrastructure.
- **Attendance.Tests.Unit:** Contains unit tests.
- **Attendance.Tests.Integration:** Contains integration tests.

## Testing

The project includes unit and integration tests.

| Test Type | Passed |
|---|---:|
| Unit Tests | 55 |
| Integration Tests | 67 |
| **Total** | **122** |

## Getting Started

### Requirements

- .NET 8 SDK
- SQL Server
- Visual Studio 2022

### Clone the Project

```bash
git clone https://github.com/Sehedalshawaf/AttendanceSystem.git
cd AttendanceSystem
```

### Database Configuration

Update the SQL Server connection string in `Attendance.Api/appsettings.json`.

Apply database migrations:

```bash
dotnet ef database update --project Attendance.Infrastructure --startup-project Attendance.Api
```

### Build and Run

```bash
dotnet restore
dotnet build
dotnet run --project Attendance.Api
```

### Run Tests

```bash
dotnet test
```

## Note

This project was developed as a backend-focused internship project. A frontend interface is not included in the current version.

## Repository

[GitHub - AttendanceSystem](https://github.com/Sehedalshawaf/AttendanceSystem)
