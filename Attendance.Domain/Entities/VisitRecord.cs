
namespace Attendance.Domain.Entities;

public class VisitRecord
{
    public int Id { get; set; }

    public int VisitorId { get; set; }

    public string IdentityNumber { get; set; } = string.Empty;

    public string Gate { get; set; } = string.Empty;

    public DateTime EntryTime { get; set; }

    public DateTime? ExitTime { get; set; }

    public Visitor Visitor { get; set; } = null!;
}
