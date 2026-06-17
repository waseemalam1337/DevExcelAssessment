using System.ComponentModel.DataAnnotations;

namespace DTOs.LeaveRequestDtos;

public class CalculateLeaveDaysDto
{
    [Required]
    public DateTime StartDate { get; set; }

    [Required]
    public DateTime EndDate { get; set; }
}

public class CalculateLeaveDaysResultDto
{
    public int DaysRequested { get; set; }

    public bool ExcludesWeekends { get; set; } = true;
}
