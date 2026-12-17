using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Attendance.Api.Swagger;

public sealed class SwaggerOperationDocumentationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
        var allowsAnonymous = metadata.OfType<IAllowAnonymous>().Any();
        var requiresAuthorization = metadata.OfType<IAuthorizeData>().Any();

        operation.Security ??= new List<OpenApiSecurityRequirement>();

        if (allowsAnonymous || !requiresAuthorization)
        {
            operation.Security.Clear();
        }
        else if (operation.Security.Count == 0)
        {
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                }] = Array.Empty<string>()
            });
        }

        var path = context.ApiDescription.RelativePath?.ToLowerInvariant() ?? string.Empty;
        var method = context.ApiDescription.HttpMethod?.ToUpperInvariant() ?? string.Empty;
        var example = GetExample(method, path);

        if (example is null || operation.RequestBody is null)
            return;

        if (operation.RequestBody.Content.TryGetValue("application/json", out var jsonContent))
            jsonContent.Example = example;
    }

    private static OpenApiObject? GetExample(string method, string path)
    {
        if (method == "POST" && path == "auth/login")
            return Obj(("email", Str("employee@example.com")), ("password", Str("Password123!")));

        if (method == "POST" && path == "auth/refresh")
            return Obj(("refreshToken", Str("your-refresh-token")));

        if (method == "POST" && path == "auth/logout")
            return Obj(("refreshToken", Str("your-refresh-token")));

        if (method == "POST" && path == "auth/change-password")
            return Obj(("oldPassword", Str("CurrentPassword123!")), ("newPassword", Str("NewPassword123!")));

        if (method == "POST" && path == "admin/employees")
            return Obj(
                ("firstName", Str("Ayşe")),
                ("lastName", Str("Yılmaz")),
                ("email", Str("ayse.yilmaz@example.com")),
                ("password", Str("Password123!")),
                ("requiredHoursPerDay", Num(8)),
                ("annualVacationDays", Num(20)),
                ("hireDate", Str("2026-01-01T00:00:00Z")));

        if (method == "POST" && path == "admin/attendance-window")
            return Obj(
                ("effectiveFrom", Str("2026-01-01")),
                ("dayAnchorLocalTime", Str("04:00:00")),
                ("checkInOpensLocalTime", Str("08:00:00")),
                ("checkInClosesLocalTime", Str("10:00:00")),
                ("startLocalTime", Str("09:30:00")),
                ("endLocalTime", Str("17:30:00")),
                ("graceMinutes", Num(10)));

        if (method == "POST" && path == "admin/work-schedule")
            return Obj(
                ("effectiveFrom", Str("2026-01-01")),
                ("days", new OpenApiArray
                {
                    new OpenApiBoolean(true),
                    new OpenApiBoolean(true),
                    new OpenApiBoolean(true),
                    new OpenApiBoolean(true),
                    new OpenApiBoolean(true),
                    new OpenApiBoolean(false),
                    new OpenApiBoolean(false)
                }));

        if (method == "POST" && path == "admin/holidays")
            return Obj(
                ("date", Str("2026-01-01T00:00:00")),
                ("name", Str("New Year's Day")),
                ("isHalfDay", new OpenApiBoolean(false)));

        if (method == "PATCH" && path == "admin/holidays/{id}")
            return Obj(
                ("date", Str("2026-01-01T00:00:00")),
                ("name", Str("New Year's Day")),
                ("isHalfDay", new OpenApiBoolean(false)));

        if (method == "POST" && path == "admin/employees/{id}/reset-password")
            return Obj(("newPassword", Str("NewPassword123!")));

        if (method == "PATCH" && path == "admin/employees/{id}")
            return Obj(
                ("firstName", Str("Ayşe")),
                ("lastName", Str("Yılmaz")),
                ("requiredHoursPerDay", Num(8)),
                ("annualVacationDays", Num(20)),
                ("hireDate", Str("2026-01-01T00:00:00Z")));

        if (method == "PATCH" && path == "admin/settings")
            return Obj(("key", Str("CompanyTimeZoneId")), ("value", Str("Europe/Istanbul")));

        if (method == "POST" && path == "me/leaves")
            return Obj(
                ("startDate", Str("2026-06-10")),
                ("endDate", Str("2026-06-12")),
                ("type", Num(0)),
                ("reason", Str("Annual leave")));

        if (method == "POST" && path == "admin/attendance")
            return Obj(
                ("employeeId", Num(1)),
                ("attendanceDate", Str("2026-06-10")),
                ("checkInAtUtc", Str("2026-06-10T06:00:00Z")),
                ("checkOutAtUtc", Str("2026-06-10T14:00:00Z")),
                ("notes", Str("Admin attendance entry")));

        if (method == "POST" && path == "admin/attendance/{id}/correct")
            return Obj(
                ("checkInAtUtc", Str("2026-06-10T06:00:00Z")),
                ("checkOutAtUtc", Str("2026-06-10T14:00:00Z")),
                ("notes", Str("Correction reason")));

        if (method == "POST" && path == "admin/employees/{id}/leave-balance/adjust")
            return Obj(
                ("year", Num(2026)),
                ("delta", Num(1)),
                ("reason", Str("Approved balance adjustment")));

        return null;
    }

    private static OpenApiObject Obj(params (string Key, IOpenApiAny Value)[] values)
    {
        var result = new OpenApiObject();
        foreach (var (key, value) in values)
            result[key] = value;
        return result;
    }

    private static OpenApiString Str(string value) => new(value);
    private static OpenApiInteger Num(int value) => new(value);
}
