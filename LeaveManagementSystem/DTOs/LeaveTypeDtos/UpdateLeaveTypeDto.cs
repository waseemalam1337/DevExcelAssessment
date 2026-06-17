using System.ComponentModel.DataAnnotations;

namespace DTOs.LeaveTypeDtos;

public class UpdateLeaveTypeDto
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Range(0, 365)]
    public int DefaultDays { get; set; }

    public bool IsAccrued { get; set; }

    [Range(0, 100)]
    public decimal AccrualRatePerMonth { get; set; }
}
