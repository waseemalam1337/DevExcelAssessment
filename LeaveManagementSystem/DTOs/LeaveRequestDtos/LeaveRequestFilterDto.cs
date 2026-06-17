using DataModel;

namespace DTOs.LeaveRequestDtos;

public class LeaveRequestFilterDto
{
    public LeaveStatus? Status { get; set; }

    public int? LeaveTypeId { get; set; }

    public int? EmployeeId { get; set; }

    public DateTime? StartDateFrom { get; set; }

    public DateTime? StartDateTo { get; set; }

    public string? SortBy { get; set; }

    public bool SortDescending { get; set; } = true;
}
