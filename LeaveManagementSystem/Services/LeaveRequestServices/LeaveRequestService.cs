using System.Globalization;
using System.Text;
using DataModel;
using DataModel.TableModels;
using DTOs.LeaveRequestDtos;
using LeaveDbContext.Data;
using Microsoft.EntityFrameworkCore;
using Services.Helpers;
using Services.LeaveBalanceServices;

namespace Services.LeaveRequestServices;

public interface ILeaveRequestService
{
    Task<IEnumerable<LeaveRequest>> GetAllAsync(LeaveRequestFilterDto? filter = null);

    Task<LeaveRequest?> GetByIdAsync(int id);

    Task<IEnumerable<LeaveRequest>> GetPendingAsync();

    Task<LeaveRequest> CreateAsync(CreateLeaveRequestDto dto);

    Task<LeaveRequest?> ApproveAsync(int id);

    Task<LeaveRequest?> RejectAsync(int id, RejectLeaveRequestDto dto);

    Task<LeaveRequest?> CancelAsync(int id);

    Task<BulkOperationResultDto> BulkApproveAsync(BulkLeaveRequestIdsDto dto);

    Task<BulkOperationResultDto> BulkRejectAsync(BulkRejectLeaveRequestDto dto);

    Task<byte[]> ExportAsync(LeaveRequestFilterDto? filter = null);

    CalculateLeaveDaysResultDto CalculateDays(CalculateLeaveDaysDto dto);
}

public class LeaveRequestService : ILeaveRequestService
{
    private readonly AppDbContext _context;
    private readonly ILeaveBalanceService _leaveBalanceService;

    public LeaveRequestService(AppDbContext context, ILeaveBalanceService leaveBalanceService)
    {
        _context = context;
        _leaveBalanceService = leaveBalanceService;
    }

    public async Task<IEnumerable<LeaveRequest>> GetAllAsync(LeaveRequestFilterDto? filter = null)
    {
        var query = ApplyFilters(QueryWithIncludes(), filter);
        query = ApplySorting(query, filter);

        return await query.ToListAsync();
    }

    public async Task<LeaveRequest?> GetByIdAsync(int id)
    {
        return await QueryWithIncludes()
            .FirstOrDefaultAsync(lr => lr.Id == id);
    }

    public async Task<IEnumerable<LeaveRequest>> GetPendingAsync()
    {
        return await QueryWithIncludes()
            .Where(lr => lr.Status == LeaveStatus.Pending)
            .OrderBy(lr => lr.StartDate)
            .ToListAsync();
    }

    public CalculateLeaveDaysResultDto CalculateDays(CalculateLeaveDaysDto dto)
    {
        var startDate = dto.StartDate.Date;
        var endDate = dto.EndDate.Date;

        if (startDate > endDate)
        {
            throw new InvalidOperationException("Start date cannot be after end date.");
        }

        return new CalculateLeaveDaysResultDto
        {
            DaysRequested = LeaveDayCalculator.CalculateWorkingDays(startDate, endDate),
            ExcludesWeekends = true
        };
    }

    public async Task<LeaveRequest> CreateAsync(CreateLeaveRequestDto dto)
    {
        var startDate = dto.StartDate.Date;
        var endDate = dto.EndDate.Date;

        if (startDate > endDate)
        {
            throw new InvalidOperationException("Start date cannot be after end date.");
        }

        var calculatedDays = LeaveDayCalculator.CalculateWorkingDays(startDate, endDate);
        if (calculatedDays <= 0)
        {
            throw new InvalidOperationException(
                "The selected date range contains no working days (weekends are excluded).");
        }

        var daysRequested = dto.DaysRequested is null or 0
            ? calculatedDays
            : dto.DaysRequested.Value;

        if (daysRequested != calculatedDays)
        {
            throw new InvalidOperationException(
                $"Days requested ({daysRequested}) does not match the calculated working days ({calculatedDays}).");
        }

        var employee = await _context.Employees
            .FirstOrDefaultAsync(e => e.Id == dto.EmployeeId)
            ?? throw new InvalidOperationException($"Employee with id {dto.EmployeeId} was not found.");

        var leaveType = await _context.LeaveTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(lt => lt.Id == dto.LeaveTypeId)
            ?? throw new InvalidOperationException($"Leave type with id {dto.LeaveTypeId} was not found.");

        await _leaveBalanceService.SyncAccruedBalancesAsync(employee.Id);

        var balance = await _context.LeaveBalances
            .FirstOrDefaultAsync(lb =>
                lb.EmployeeId == dto.EmployeeId &&
                lb.LeaveTypeId == dto.LeaveTypeId);

        if (balance is null)
        {
            throw new InvalidOperationException(
                "No leave balance found for this employee and leave type.");
        }

        var pendingReserved = await GetPendingDaysReservedAsync(
            dto.EmployeeId,
            dto.LeaveTypeId);

        var availableBalance = balance.RemainingDays - pendingReserved;
        if (availableBalance < daysRequested)
        {
            throw new InvalidOperationException(
                $"Insufficient leave balance. Available: {availableBalance} (after pending requests), requested: {daysRequested}.");
        }

        if (await HasOverlappingRequestAsync(dto.EmployeeId, startDate, endDate))
        {
            throw new InvalidOperationException(
                "This leave request overlaps with an existing pending or approved request for the same employee.");
        }

        var leaveRequest = new LeaveRequest
        {
            EmployeeId = dto.EmployeeId,
            LeaveTypeId = dto.LeaveTypeId,
            StartDate = startDate,
            EndDate = endDate,
            DaysRequested = daysRequested,
            Reason = dto.Reason.Trim(),
            Status = LeaveStatus.Pending
        };

        _context.LeaveRequests.Add(leaveRequest);
        await _context.SaveChangesAsync();

        return await LoadLeaveRequestAsync(leaveRequest.Id);
    }

    public async Task<LeaveRequest?> ApproveAsync(int id)
    {
        var leaveRequest = await _context.LeaveRequests
            .FirstOrDefaultAsync(lr => lr.Id == id);

        if (leaveRequest is null)
        {
            return null;
        }

        await ApproveLeaveRequestAsync(leaveRequest);
        await _context.SaveChangesAsync();

        return await LoadLeaveRequestAsync(id);
    }

    public async Task<LeaveRequest?> RejectAsync(int id, RejectLeaveRequestDto dto)
    {
        var leaveRequest = await _context.LeaveRequests
            .FirstOrDefaultAsync(lr => lr.Id == id);

        if (leaveRequest is null)
        {
            return null;
        }

        await RestoreBalanceIfApprovedAsync(leaveRequest);
        RejectLeaveRequest(leaveRequest, dto.RejectionReason);
        await _context.SaveChangesAsync();

        return await LoadLeaveRequestAsync(id);
    }

    public async Task<LeaveRequest?> CancelAsync(int id)
    {
        var leaveRequest = await _context.LeaveRequests
            .FirstOrDefaultAsync(lr => lr.Id == id);

        if (leaveRequest is null)
        {
            return null;
        }

        if (leaveRequest.Status is LeaveStatus.Rejected or LeaveStatus.Cancelled)
        {
            throw new InvalidOperationException(
                $"Leave request cannot be cancelled. Current status: {leaveRequest.Status}.");
        }

        await RestoreBalanceIfApprovedAsync(leaveRequest);
        CancelLeaveRequest(leaveRequest);
        await _context.SaveChangesAsync();

        return await LoadLeaveRequestAsync(id);
    }

    public async Task<BulkOperationResultDto> BulkApproveAsync(BulkLeaveRequestIdsDto dto)
    {
        var result = new BulkOperationResultDto { TotalRequested = dto.Ids.Count };

        foreach (var id in dto.Ids.Distinct())
        {
            try
            {
                var leaveRequest = await _context.LeaveRequests
                    .FirstOrDefaultAsync(lr => lr.Id == id);

                if (leaveRequest is null)
                {
                    result.Errors.Add(new BulkOperationErrorDto
                    {
                        Id = id,
                        Error = $"Leave request with id {id} was not found."
                    });
                    continue;
                }

                await ApproveLeaveRequestAsync(leaveRequest);
                await _context.SaveChangesAsync();
                result.ProcessedIds.Add(id);
            }
            catch (InvalidOperationException ex)
            {
                result.Errors.Add(new BulkOperationErrorDto { Id = id, Error = ex.Message });
            }
        }

        result.Succeeded = result.ProcessedIds.Count;
        result.Failed = result.Errors.Count;
        return result;
    }

    public async Task<BulkOperationResultDto> BulkRejectAsync(BulkRejectLeaveRequestDto dto)
    {
        var result = new BulkOperationResultDto { TotalRequested = dto.Ids.Count };

        foreach (var id in dto.Ids.Distinct())
        {
            try
            {
                var leaveRequest = await _context.LeaveRequests
                    .FirstOrDefaultAsync(lr => lr.Id == id);

                if (leaveRequest is null)
                {
                    result.Errors.Add(new BulkOperationErrorDto
                    {
                        Id = id,
                        Error = $"Leave request with id {id} was not found."
                    });
                    continue;
                }

                await RestoreBalanceIfApprovedAsync(leaveRequest);
                RejectLeaveRequest(leaveRequest, dto.RejectionReason);
                await _context.SaveChangesAsync();
                result.ProcessedIds.Add(id);
            }
            catch (InvalidOperationException ex)
            {
                result.Errors.Add(new BulkOperationErrorDto { Id = id, Error = ex.Message });
            }
        }

        result.Succeeded = result.ProcessedIds.Count;
        result.Failed = result.Errors.Count;
        return result;
    }

    public async Task<byte[]> ExportAsync(LeaveRequestFilterDto? filter = null)
    {
        var query = ApplyFilters(QueryWithIncludes(), filter);
        query = ApplySorting(query, filter);

        var leaveRequests = await query.ToListAsync();

        var csv = new StringBuilder();
        csv.AppendLine("Id,EmployeeName,LeaveTypeName,StartDate,EndDate,DaysRequested,Reason,Status,RejectionReason");

        foreach (var request in leaveRequests)
        {
            csv.AppendLine(string.Join(",",
                request.Id,
                EscapeCsv(request.Employee?.FullName ?? string.Empty),
                EscapeCsv(request.LeaveType?.Name ?? string.Empty),
                request.StartDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                request.EndDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                request.DaysRequested,
                EscapeCsv(request.Reason),
                request.Status,
                EscapeCsv(request.RejectionReason ?? string.Empty)));
        }

        return Encoding.UTF8.GetBytes(csv.ToString());
    }

    private IQueryable<LeaveRequest> QueryWithIncludes()
    {
        return _context.LeaveRequests
            .AsNoTracking()
            .Include(lr => lr.Employee)
            .Include(lr => lr.LeaveType);
    }

    private static IQueryable<LeaveRequest> ApplyFilters(
        IQueryable<LeaveRequest> query,
        LeaveRequestFilterDto? filter)
    {
        if (filter is null)
        {
            return query;
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(lr => lr.Status == filter.Status.Value);
        }

        if (filter.LeaveTypeId.HasValue)
        {
            query = query.Where(lr => lr.LeaveTypeId == filter.LeaveTypeId.Value);
        }

        if (filter.EmployeeId.HasValue)
        {
            query = query.Where(lr => lr.EmployeeId == filter.EmployeeId.Value);
        }

        if (filter.StartDateFrom.HasValue)
        {
            var from = filter.StartDateFrom.Value.Date;
            query = query.Where(lr => lr.StartDate >= from);
        }

        if (filter.StartDateTo.HasValue)
        {
            var to = filter.StartDateTo.Value.Date;
            query = query.Where(lr => lr.StartDate <= to);
        }

        return query;
    }

    private static IQueryable<LeaveRequest> ApplySorting(
        IQueryable<LeaveRequest> query,
        LeaveRequestFilterDto? filter)
    {
        var sortBy = filter?.SortBy?.ToLowerInvariant() ?? "startdate";
        var descending = filter?.SortDescending ?? true;

        return sortBy switch
        {
            "enddate" => descending
                ? query.OrderByDescending(lr => lr.EndDate)
                : query.OrderBy(lr => lr.EndDate),
            "status" => descending
                ? query.OrderByDescending(lr => lr.Status)
                : query.OrderBy(lr => lr.Status),
            "daysrequested" => descending
                ? query.OrderByDescending(lr => lr.DaysRequested)
                : query.OrderBy(lr => lr.DaysRequested),
            _ => descending
                ? query.OrderByDescending(lr => lr.StartDate)
                : query.OrderBy(lr => lr.StartDate)
        };
    }

    private async Task ApproveLeaveRequestAsync(LeaveRequest leaveRequest)
    {
        if (leaveRequest.Status != LeaveStatus.Pending)
        {
            throw new InvalidOperationException(
                $"Only pending leave requests can be approved. Current status: {leaveRequest.Status}.");
        }

        if (await HasOverlappingRequestAsync(
                leaveRequest.EmployeeId,
                leaveRequest.StartDate,
                leaveRequest.EndDate,
                leaveRequest.Id))
        {
            throw new InvalidOperationException(
                "This leave request overlaps with an existing pending or approved request for the same employee.");
        }

        await _leaveBalanceService.SyncAccruedBalancesAsync(leaveRequest.EmployeeId);

        var balance = await _context.LeaveBalances
            .FirstOrDefaultAsync(lb =>
                lb.EmployeeId == leaveRequest.EmployeeId &&
                lb.LeaveTypeId == leaveRequest.LeaveTypeId);

        if (balance is null)
        {
            throw new InvalidOperationException(
                "No leave balance found for this employee and leave type.");
        }

        var pendingReserved = await GetPendingDaysReservedAsync(
            leaveRequest.EmployeeId,
            leaveRequest.LeaveTypeId,
            leaveRequest.Id);

        var availableBalance = balance.RemainingDays - pendingReserved;
        if (availableBalance < leaveRequest.DaysRequested)
        {
            throw new InvalidOperationException(
                $"Insufficient leave balance. Available: {availableBalance} (after other pending requests), requested: {leaveRequest.DaysRequested}.");
        }

        balance.UsedDays += leaveRequest.DaysRequested;
        balance.RemainingDays -= leaveRequest.DaysRequested;
        leaveRequest.Status = LeaveStatus.Approved;
        leaveRequest.RejectionReason = null;
    }

    private static void RejectLeaveRequest(LeaveRequest leaveRequest, string rejectionReason)
    {
        if (leaveRequest.Status != LeaveStatus.Pending && leaveRequest.Status != LeaveStatus.Approved)
        {
            throw new InvalidOperationException(
                $"Leave request cannot be rejected. Current status: {leaveRequest.Status}.");
        }

        leaveRequest.Status = LeaveStatus.Rejected;
        leaveRequest.RejectionReason = rejectionReason.Trim();
    }

    private static void CancelLeaveRequest(LeaveRequest leaveRequest)
    {
        leaveRequest.Status = LeaveStatus.Cancelled;
        leaveRequest.RejectionReason = null;
    }

    private async Task RestoreBalanceIfApprovedAsync(LeaveRequest leaveRequest)
    {
        if (leaveRequest.Status != LeaveStatus.Approved)
        {
            return;
        }

        var balance = await _context.LeaveBalances
            .FirstOrDefaultAsync(lb =>
                lb.EmployeeId == leaveRequest.EmployeeId &&
                lb.LeaveTypeId == leaveRequest.LeaveTypeId);

        if (balance is not null)
        {
            balance.UsedDays -= leaveRequest.DaysRequested;
            balance.RemainingDays += leaveRequest.DaysRequested;
        }
    }

    private async Task<decimal> GetPendingDaysReservedAsync(
        int employeeId,
        int leaveTypeId,
        int? excludeRequestId = null)
    {
        var query = _context.LeaveRequests.Where(lr =>
            lr.EmployeeId == employeeId &&
            lr.LeaveTypeId == leaveTypeId &&
            lr.Status == LeaveStatus.Pending);

        if (excludeRequestId.HasValue)
        {
            query = query.Where(lr => lr.Id != excludeRequestId.Value);
        }

        return await query.SumAsync(lr => lr.DaysRequested);
    }

    private async Task<bool> HasOverlappingRequestAsync(
        int employeeId,
        DateTime startDate,
        DateTime endDate,
        int? excludeRequestId = null)
    {
        var query = _context.LeaveRequests
            .Where(lr =>
                lr.EmployeeId == employeeId &&
                (lr.Status == LeaveStatus.Pending || lr.Status == LeaveStatus.Approved) &&
                lr.StartDate <= endDate &&
                lr.EndDate >= startDate);

        if (excludeRequestId.HasValue)
        {
            query = query.Where(lr => lr.Id != excludeRequestId.Value);
        }

        return await query.AnyAsync();
    }

    private async Task<LeaveRequest> LoadLeaveRequestAsync(int id)
    {
        return await QueryWithIncludes()
            .FirstAsync(lr => lr.Id == id);
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains('"') || value.Contains(',') || value.Contains('\n'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}
