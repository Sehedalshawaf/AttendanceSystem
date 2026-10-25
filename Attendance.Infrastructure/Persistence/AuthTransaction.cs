using Attendance.Application.Interfaces;

namespace Attendance.Infrastructure.Persistence;

public class AuthTransaction : IAuthTransaction
{
    private readonly AttendanceDbContext _context;

    public AuthTransaction(AttendanceDbContext context)
    {
        _context = context;
    }

    public async Task ExecuteAsync(Func<Task> operation)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        await operation();

        await transaction.CommitAsync();
    }
}