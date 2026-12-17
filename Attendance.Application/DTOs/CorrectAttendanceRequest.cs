using System.ComponentModel.DataAnnotations;
namespace Attendance.Application.DTOs;

public class CorrectAttendanceRequest
{
    [Range(typeof(DateTime), "0001-01-02", "9999-12-31")]
public DateTime CheckInAtUtc { get; set; }

    public DateTime? CheckOutAtUtc { get; set; }

    public string? Notes { get; set; }
}
