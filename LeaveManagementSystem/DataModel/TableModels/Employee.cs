using System.Text.Json.Serialization;

namespace DataModel.TableModels;

public class Employee
{
    public int Id { get; set; }

    public string EmployeeCode { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Department { get; set; } = string.Empty;

    public DateTime HireDate { get; set; }

    public bool IsActive { get; set; } = true;

    [JsonIgnore]
    public ICollection<LeaveRequest> LeaveRequests { get; set; } = new List<LeaveRequest>();

    [JsonIgnore]
    public ICollection<LeaveBalance> LeaveBalances { get; set; } = new List<LeaveBalance>();
}
