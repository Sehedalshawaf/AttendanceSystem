using Attendance.Application.DTOs;
using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;
using Attendance.Domain.Enums;

namespace Attendance.Application.Services;

public class EmployeeService
{
    private readonly IUserRepository _userRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IAuthTransaction _transaction;

    private readonly ILeaveBalanceService _leaveBalanceService;
    private readonly CompanyTimeZoneService _companyTimeZoneService;

    public EmployeeService(
    IUserRepository userRepository,
    IEmployeeRepository employeeRepository,
    IPasswordHasher passwordHasher,
    IAuthTransaction transaction,
    IRefreshTokenRepository refreshTokenRepository,
    ILeaveBalanceService leaveBalanceService,
    CompanyTimeZoneService companyTimeZoneService)
    {
        _userRepository = userRepository;
        _employeeRepository = employeeRepository;
        _passwordHasher = passwordHasher;
        _transaction = transaction;
        _refreshTokenRepository = refreshTokenRepository;
        _leaveBalanceService = leaveBalanceService;
        _companyTimeZoneService = companyTimeZoneService;
    }
    public async Task<Employee> CreateEmployeeAsync(CreateEmployeeRequest request)
{
    for (int attempt = 0; attempt < 2; attempt++)
    {
        try
        {
            Employee? createdEmployee = null;

            await _transaction.ExecuteAsync(async () =>
            {
                int nextCode =
                    await _employeeRepository.GetMaxEmployeeCodeNumberAsync() + 1;

                var user = new User
                {
                    Email = request.Email,
                    PasswordHash = _passwordHasher.Hash(request.Password),
                    Role = UserRole.Employee
                };

                var employee = new Employee
                {
                    User = user,
                    FirstName = request.FirstName,
                    LastName = request.LastName,
                    Code = $"EMP-{nextCode:D4}",
                    RequiredHoursPerDay = request.RequiredHoursPerDay,
                    AnnualVacationDays = request.AnnualVacationDays,
                    HireDate = request.HireDate
                };

                await _userRepository.AddAsync(user);
                await _employeeRepository.AddAsync(employee);

                await _userRepository.SaveChangesAsync();

                var companyDate = await _companyTimeZoneService.GetCompanyDateAsync();

                await _leaveBalanceService.EnsureYearRowAsync(
                    employee.Id,
                    companyDate.Year);

                createdEmployee = employee;
            });

            return createdEmployee!;
        }
        catch (Exception ex) when (
            attempt == 0 &&
            _employeeRepository.IsEmployeeCodeConflict(ex))
        {
            _employeeRepository.ClearTracking();
        }
    }

    throw new InvalidOperationException(
        "Employee creation failed after retry.");
}
public async Task<(List<Employee> Items, int TotalCount)> GetEmployeesAsync(
    string? search,
    bool? active,
    int page,
    int pageSize)
{
    return await _employeeRepository.GetAllAsync(
        search,
        active,
        page,
        pageSize);
}
public async Task<Employee?> GetEmployeeByIdAsync(int id)
{
    var employee = await _employeeRepository.GetByIdAsync(id);

    if (employee == null)
        return null;

    var companyDate = await _companyTimeZoneService.GetCompanyDateAsync();

    await _leaveBalanceService.EnsureYearRowAsync(
        employee.Id,
        companyDate.Year);

    return employee;
}

public async Task<int> GetEmployeeVacationBalanceAsync(int employeeId)
{
    var companyDate = await _companyTimeZoneService.GetCompanyDateAsync();

    return await _leaveBalanceService.GetBalanceAsync(
        employeeId,
        companyDate.Year);
}
public async Task<Employee?> UpdateEmployeeAsync(
    int id,
    UpdateEmployeeRequest request)
{
    var employee = await _employeeRepository.GetByIdAsync(id);

    if (employee == null)
        return null;

    if (request.FirstName != null)
        employee.FirstName = request.FirstName;

    if (request.LastName != null)
        employee.LastName = request.LastName;

    if (request.RequiredHoursPerDay.HasValue)
        employee.RequiredHoursPerDay = request.RequiredHoursPerDay.Value;

    if (request.AnnualVacationDays.HasValue)
        employee.AnnualVacationDays = request.AnnualVacationDays.Value;

    if (request.HireDate.HasValue)
        employee.HireDate = request.HireDate.Value;

    await _employeeRepository.UpdateAsync(employee);

    return employee;
}
public async Task<bool> ResetEmployeePasswordAsync(
    int employeeId,
    string newPassword)
{
    var employee = await _employeeRepository.GetByIdAsync(employeeId);

    if (employee == null)
        return false;

    var user = await _userRepository.GetByIdAsync(employee.UserId);

    if (user == null)
        return false;

    user.PasswordHash = _passwordHasher.Hash(newPassword);
    user.UpdatedAtUtc = DateTime.UtcNow;

    await _transaction.ExecuteAsync(async () =>
{
    await _refreshTokenRepository.RevokeAllByUserIdAsync(
        user.Id,
        DateTime.UtcNow);

    await _userRepository.SaveChangesAsync();
});

    return true;
}
public async Task<bool> DeactivateEmployeeAsync(int employeeId)
{
    var employee = await _employeeRepository.GetByIdAsync(employeeId);

    if (employee == null)
        return false;

    var user = await _userRepository.GetByIdAsync(employee.UserId);

    if (user == null)
        return false;

    var now = DateTime.UtcNow;

    employee.IsActive = false;
    employee.DeactivatedAtUtc = now;

    user.IsActive = false;
    user.DeactivatedAtUtc = now;
    user.UpdatedAtUtc = now;

    await _transaction.ExecuteAsync(async () =>
    {
        await _employeeRepository.DeactivateAsync(employee);

        await _refreshTokenRepository.RevokeAllByUserIdAsync(
            user.Id, now);

        await _userRepository.SaveChangesAsync();
    });

    return true;
}
public async Task<bool> ReactivateEmployeeAsync(int employeeId)
{
    var employee = await _employeeRepository.GetByIdAsync(employeeId);

    if (employee == null)
        return false;

    var user = await _userRepository.GetByIdAsync(employee.UserId);

    if (user == null)
        return false;

    employee.IsActive = true;
    employee.DeactivatedAtUtc = null;

    user.IsActive = true;
    user.DeactivatedAtUtc = null;
    user.UpdatedAtUtc = DateTime.UtcNow;

    await _transaction.ExecuteAsync(async () =>
    {
        await _employeeRepository.ReactivateAsync(employee);
        await _userRepository.SaveChangesAsync();
    });

    return true;
}
}