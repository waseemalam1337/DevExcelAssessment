using System.Text.Json.Serialization;

namespace DataModel.TableModels;

public class LeaveRequest
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }

    public int LeaveTypeId { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public int DaysRequested { get; set; }

    public string Reason { get; set; } = string.Empty;

    public LeaveStatus Status { get; set; }

    public string? RejectionReason { get; set; }

    public Employee Employee { get; set; } = null!;

    public LeaveType LeaveType { get; set; } = null!;
}
