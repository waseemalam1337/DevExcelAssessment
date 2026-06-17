using DataModel.TableModels;
using DTOs.SettlementDtos;
using LeaveDbContext.Data;
using Microsoft.EntityFrameworkCore;

namespace Services.SettlementServices;

public interface ISettlementService
{
    Task<IEnumerable<LeaveSettlement>> GetAllAsync();

    Task<LeaveSettlement?> GetByIdAsync(int id);

    Task<LeaveSettlement> CreateAsync(CreateSettlementDto dto);

    IReadOnlyList<SettlementHistoryEntryDto> GetHistory();
}

public class SettlementService : ISettlementService
{
    private readonly AppDbContext _context;
    private readonly ISettlementHistoryStore _historyStore;

    public SettlementService(AppDbContext context, ISettlementHistoryStore historyStore)
    {
        _context = context;
        _historyStore = historyStore;
    }

    public async Task<IEnumerable<LeaveSettlement>> GetAllAsync()
    {
        return await _context.LeaveSettlements
            .AsNoTracking()
            .OrderByDescending(s => s.SettlementDate)
            .ThenByDescending(s => s.Id)
            .ToListAsync();
    }

    public async Task<LeaveSettlement?> GetByIdAsync(int id)
    {
        return await _context.LeaveSettlements
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<LeaveSettlement> CreateAsync(CreateSettlementDto dto)
    {
        if (dto.AdjustmentDays == 0)
        {
            throw new InvalidOperationException("Adjustment days cannot be zero.");
        }

        var employeeExists = await _context.Employees.AnyAsync(e => e.Id == dto.EmployeeId);
        if (!employeeExists)
        {
            throw new KeyNotFoundException($"Employee with id {dto.EmployeeId} was not found.");
        }

        var leaveTypeExists = await _context.LeaveTypes.AnyAsync(lt => lt.Id == dto.LeaveTypeId);
        if (!leaveTypeExists)
        {
            throw new KeyNotFoundException($"Leave type with id {dto.LeaveTypeId} was not found.");
        }

        var settlement = new LeaveSettlement
        {
            EmployeeId = dto.EmployeeId,
            LeaveTypeId = dto.LeaveTypeId,
            AdjustmentDays = dto.AdjustmentDays,
            Remarks = dto.Remarks.Trim(),
            SettlementDate = (dto.SettlementDate ?? DateTime.UtcNow).Date
        };

        await ApplyBalanceAdjustmentAsync(dto.EmployeeId, dto.LeaveTypeId, dto.AdjustmentDays);

        _context.LeaveSettlements.Add(settlement);
        await _context.SaveChangesAsync();

        _historyStore.Add(new SettlementHistoryEntryDto
        {
            SettlementId = settlement.Id,
            EmployeeId = settlement.EmployeeId,
            LeaveTypeId = settlement.LeaveTypeId,
            AdjustmentDays = settlement.AdjustmentDays,
            Remarks = settlement.Remarks,
            SettlementDate = settlement.SettlementDate,
            LoggedAt = DateTime.UtcNow
        });

        return settlement;
    }

    public IReadOnlyList<SettlementHistoryEntryDto> GetHistory() => _historyStore.GetAll();

    private async Task ApplyBalanceAdjustmentAsync(int employeeId, int leaveTypeId, decimal adjustmentDays)
    {
        var balance = await _context.LeaveBalances
            .FirstOrDefaultAsync(lb =>
                lb.EmployeeId == employeeId &&
                lb.LeaveTypeId == leaveTypeId);

        if (balance is null)
        {
            if (adjustmentDays < 0)
            {
                throw new InvalidOperationException(
                    "Cannot apply a negative adjustment because no leave balance exists for this employee and leave type.");
            }

            _context.LeaveBalances.Add(new LeaveBalance
            {
                EmployeeId = employeeId,
                LeaveTypeId = leaveTypeId,
                TotalDays = adjustmentDays,
                UsedDays = 0,
                RemainingDays = adjustmentDays
            });

            return;
        }

        var newRemaining = balance.RemainingDays + adjustmentDays;
        if (newRemaining < 0)
        {
            throw new InvalidOperationException(
                $"Adjustment would result in negative remaining balance. Current remaining: {balance.RemainingDays}.");
        }

        balance.TotalDays += adjustmentDays;
        balance.RemainingDays = newRemaining;
    }
}
