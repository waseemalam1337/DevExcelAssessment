using System.ComponentModel.DataAnnotations;

namespace DTOs.LeaveRequestDtos;

public class CreateLeaveRequestDto
{
    [Required]
    public int EmployeeId { get; set; }

    [Required]
    public int LeaveTypeId { get; set; }

    [Required]
    public DateTime StartDate { get; set; }

    [Required]
    public DateTime EndDate { get; set; }

    /// <summary>
    /// Optional. If omitted or zero, days are auto-calculated (weekends excluded).
    /// </summary>
    [Range(0, 365)]
    public int? DaysRequested { get; set; }

    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}
