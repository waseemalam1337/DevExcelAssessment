using System.ComponentModel.DataAnnotations;

namespace DTOs.LeaveRequestDtos;

public class BulkLeaveRequestIdsDto
{
    [Required]
    [MinLength(1)]
    public List<int> Ids { get; set; } = new();
}
