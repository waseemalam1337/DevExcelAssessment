using System.ComponentModel.DataAnnotations;

namespace DTOs.LeaveRequestDtos;

public class RejectLeaveRequestDto
{
    [Required]
    [MaxLength(500)]
    public string RejectionReason { get; set; } = string.Empty;
}
