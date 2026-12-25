using Attendance.Application.Services;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Attendance.Application.Interfaces;
using Attendance.Application.Leaves;
using Attendance.Api.Data;
using Attendance.Api.ExceptionHandling;
using Attendance.Application.Reports;
using Attendance.Infrastructure.Security;
using Attendance.Infrastructure.Persistence;
using Attendance.Api.Swagger;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddMemoryCache();
builder.Services.AddScoped<IPasswordHasher, IdentityPasswordHasher>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IRefreshTokenService, RefreshTokenService>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IHolidayRepository, HolidayRepository>();
builder.Services.AddScoped<IAppSettingRepository, AppSettingRepository>();
builder.Services.AddScoped<IWorkDayScheduleRepository, WorkDayScheduleRepository>();
builder.Services.AddScoped<ILeaveBalanceRepository, LeaveBalanceRepository>();
builder.Services.AddScoped<LeaveService>();
builder.Services.AddScoped<IAttendanceWindowRepository, AttendanceWindowRepository>();
builder.Services.AddScoped<IAttendanceRecordRepository, AttendanceRecordRepository>();
builder.Services.AddScoped<IEffectiveConfig>(
    provider => provider.GetRequiredService<AttendanceWindowRepository>());
builder.Services.AddScoped<WorkDayScheduleService>();
builder.Services.AddScoped<AttendanceWindowService>();
builder.Services.AddScoped<CompanyTimeZoneService>();
builder.Services.AddScoped<AttendanceService>();
builder.Services.AddScoped<AdminAttendanceService>();
builder.Services.AddScoped<AttendanceReportService>();
builder.Services.AddScoped<OvertimeReportService>();
builder.Services.AddScoped<MissingAttendanceReportService>();
builder.Services.AddScoped<EmployeeService>();
builder.Services.AddScoped<HolidayService>();
builder.Services.AddScoped<ILeaveBalanceService, LeaveBalanceService>();
builder.Services.AddSingleton<TurkishHolidayGenerator>();
builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
builder.Services.AddScoped<LoginService>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddScoped<RefreshTokenManager>();
builder.Services.AddScoped<LogoutManager>();
builder.Services.AddScoped<ChangePasswordManager>();
builder.Services.AddScoped<IAuthTransaction, AuthTransaction>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],

            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],

            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
    Encoding.UTF8.GetBytes(
        builder.Configuration["Jwt:Key"]
        ?? throw new InvalidOperationException("Jwt:Key eksik."))),

            RoleClaimType = "role",
            NameClaimType = "sub"
        };
    });

builder.Services.AddDbContext<AttendanceDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Add services to the container.
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});
builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "AttendanceSystem API",
        Version = "v1"
    });

    options.AddSecurityDefinition("Bearer",
        new Microsoft.OpenApi.Models.OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = Microsoft.OpenApi.Models.ParameterLocation.Header,
            Description = "JWT token giriniz."
        });

    options.OperationFilter<SwaggerOperationDocumentationFilter>();

    options.TagActionsBy(api =>
    {
        var path = api.RelativePath?.ToLowerInvariant() ?? "";

        if (path.StartsWith("auth"))
            return new[] { "Auth" };

        if (path.Contains("leave-balance"))
            return new[] { "Leave" };

        if (path.StartsWith("admin/employees"))
            return new[] { "Employees" };

        if (path.StartsWith("admin/holidays") ||
            path.StartsWith("admin/settings") ||
            path.StartsWith("admin/work-schedule") ||
            path.StartsWith("admin/attendance-window"))
            return new[] { "Config" };

        if (path.StartsWith("admin/reports"))
            return new[] { "Reports" };

        if (path.StartsWith("admin/leaves") ||
            path.StartsWith("me/leaves"))
            return new[] { "Leave" };

        if (path.StartsWith("admin/attendance") ||
            path.StartsWith("me/attendance") ||
            path.Contains("check-in") ||
            path.Contains("check-out"))
            return new[] { "Attendance" };

        return new[] { "Other" };
    });
});

var app = builder.Build();
if (app.Environment.IsDevelopment() &&
    Environment.GetEnvironmentVariable("ATTENDANCE_SEED_ENABLED") == "true")
{
    using var scope = app.Services.CreateScope();

    var db = scope.ServiceProvider
        .GetRequiredService<AttendanceDbContext>();

    var passwordHasher = scope.ServiceProvider
        .GetRequiredService<IPasswordHasher>();

    var timeProvider = scope.ServiceProvider
        .GetRequiredService<TimeProvider>();

    await DevelopmentSeed.InitializeAsync(
        db,
        passwordHasher,
        timeProvider);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler();
app.UseHttpsRedirection();

app.UseCors("FrontendPolicy");

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.MapGet("/health", () => Results.Ok());

app.Run();

public partial class Program { }
