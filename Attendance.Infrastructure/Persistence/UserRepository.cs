using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Attendance.Infrastructure.Persistence;

public class UserRepository : IUserRepository
{
    private readonly AttendanceDbContext _context;

    public UserRepository(AttendanceDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        return await _context.Users
            .Include(u => u.Employee)
            .FirstOrDefaultAsync(u => u.Email == email);
    }

    public async Task<User?> GetByIdAsync(int userId)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.Id == userId);
    }

    public async Task AddAsync(User user)
{
    await _context.Users.AddAsync(user);
}

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
