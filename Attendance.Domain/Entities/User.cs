
using Attendance.Domain.Enums;

namespace Attendance.Domain.Entities;

public class User
{
    public int Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime? DeactivatedAtUtc { get; set; }
    
public DateTime CreatedAtUtc { get; set; }

public DateTime UpdatedAtUtc { get; set; }


    public Employee? Employee { get; set; }
}
