namespace Attendance.Api.DTOs;

public class WorkDayScheduleResponse
{
    public int Id { get; set; }

    public DateOnly EffectiveFrom { get; set; }

    public int CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public List<WorkDayScheduleDayResponse> Days { get; set; } = new();
}

public class WorkDayScheduleDayResponse
{
    public byte DayOfWeek { get; set; }

    public bool IsWorkDay { get; set; }
}


public class WorkDayScheduleHistoryResponse
{
    public WorkDayScheduleResponse? Current { get; set; }

    public List<WorkDayScheduleResponse> Items { get; set; } = new();

    public int Page { get; set; }

    public int PageSize { get; set; }

    public int Total { get; set; }
}
