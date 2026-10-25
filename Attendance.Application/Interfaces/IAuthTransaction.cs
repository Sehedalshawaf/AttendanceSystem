namespace Attendance.Application.Interfaces;

public interface IAuthTransaction
{
    Task ExecuteAsync(Func<Task> operation);
}