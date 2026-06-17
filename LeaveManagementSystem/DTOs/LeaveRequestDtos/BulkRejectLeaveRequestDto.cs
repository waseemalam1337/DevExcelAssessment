using System.ComponentModel.DataAnnotations;

namespace DTOs.LeaveRequestDtos;

public class BulkRejectLeaveRequestDto
{
    [Required]
    [MinLength(1)]
    public List<int> Ids { get; set; } = new();

    [Required]
    [MaxLength(500)]
    public string RejectionReason { get; set; } = string.Empty;
}
