using Attendance.Domain.Entities;

namespace Attendance.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);
}