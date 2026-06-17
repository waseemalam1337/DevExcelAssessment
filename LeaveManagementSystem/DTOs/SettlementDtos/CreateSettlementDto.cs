using System.ComponentModel.DataAnnotations;

namespace DTOs.SettlementDtos;

public class CreateSettlementDto
{
    [Required]
    public int EmployeeId { get; set; }

    [Required]
    public int LeaveTypeId { get; set; }

    [Required]
    public decimal AdjustmentDays { get; set; }

    [Required]
    [MaxLength(500)]
    public string Remarks { get; set; } = string.Empty;

    public DateTime? SettlementDate { get; set; }
}
