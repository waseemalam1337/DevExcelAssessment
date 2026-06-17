namespace DTOs.LeaveRequestDtos;

public class BulkOperationResultDto
{
    public int TotalRequested { get; set; }

    public int Succeeded { get; set; }

    public int Failed { get; set; }

    public List<int> ProcessedIds { get; set; } = new();

    public List<BulkOperationErrorDto> Errors { get; set; } = new();
}

public class BulkOperationErrorDto
{
    public int Id { get; set; }

    public string Error { get; set; } = string.Empty;
}
