using Attendance.Domain.Entities;

namespace Attendance.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByIdAsync(int userId);
    Task AddAsync(User user);
    Task SaveChangesAsync();
}