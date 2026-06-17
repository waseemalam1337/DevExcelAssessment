using System.ComponentModel.DataAnnotations;

namespace DTOs.EmployeeDtos;

public class CreateEmployeeDto
{
    [Required]
    [MaxLength(20)]
    public string EmployeeCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Department { get; set; } = string.Empty;

    [Required]
    public DateTime HireDate { get; set; }

    public bool IsActive { get; set; } = true;
}
