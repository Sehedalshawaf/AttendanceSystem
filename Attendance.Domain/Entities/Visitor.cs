
namespace Attendance.Domain.Entities;

public class Visitor
{
    public int Id { get; set; }

    public string IdentityNumber { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Company { get; set; } = string.Empty;
}
