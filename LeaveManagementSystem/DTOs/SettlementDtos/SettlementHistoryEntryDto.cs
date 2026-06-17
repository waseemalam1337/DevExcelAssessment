namespace DTOs.SettlementDtos;

public class SettlementHistoryEntryDto
{
    public int SettlementId { get; set; }

    public int EmployeeId { get; set; }

    public int LeaveTypeId { get; set; }

    public decimal AdjustmentDays { get; set; }

    public string Remarks { get; set; } = string.Empty;

    public DateTime SettlementDate { get; set; }

    public DateTime LoggedAt { get; set; }
}
