using DataModel.TableModels;
using LeaveDbContext.Data;
using Microsoft.EntityFrameworkCore;
using Services.Helpers;

namespace Services.LeaveBalanceServices;

public interface ILeaveBalanceService
{
    Task<IEnumerable<LeaveBalance>> GetByEmployeeIdAsync(int employeeId);

    Task<LeaveBalance?> GetByEmployeeAndLeaveTypeAsync(int employeeId, int leaveTypeId);

    Task SyncAccruedBalancesAsync(int employeeId);
}

public class LeaveBalanceService : ILeaveBalanceService
{
    private readonly AppDbContext _context;

    public LeaveBalanceService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<LeaveBalance>> GetByEmployeeIdAsync(int employeeId)
    {
        await EnsureEmployeeExistsAsync(employeeId);
        await SyncAccruedBalancesAsync(employeeId);

        return await _context.LeaveBalances
            .AsNoTracking()
            .Include(lb => lb.Employee)
            .Include(lb => lb.LeaveType)
            .Where(lb => lb.EmployeeId == employeeId)
            .OrderBy(lb => lb.LeaveType!.Name)
            .ToListAsync();
    }

    public async Task<LeaveBalance?> GetByEmployeeAndLeaveTypeAsync(int employeeId, int leaveTypeId)
    {
        await EnsureEmployeeExistsAsync(employeeId);
        await EnsureLeaveTypeExistsAsync(leaveTypeId);
        await SyncAccruedBalancesAsync(employeeId);

        return await _context.LeaveBalances
            .AsNoTracking()
            .Include(lb => lb.Employee)
            .Include(lb => lb.LeaveType)
            .FirstOrDefaultAsync(lb =>
                lb.EmployeeId == employeeId &&
                lb.LeaveTypeId == leaveTypeId);
    }

    public async Task SyncAccruedBalancesAsync(int employeeId)
    {
        var employee = await _context.Employees
            .FirstOrDefaultAsync(e => e.Id == employeeId);

        if (employee is null)
        {
            return;
        }

        var balances = await _context.LeaveBalances
            .Include(lb => lb.LeaveType)
            .Where(lb => lb.EmployeeId == employeeId)
            .ToListAsync();

        var today = DateTime.UtcNow.Date;
        var changed = false;

        foreach (var balance in balances.Where(b => b.LeaveType!.IsAccrued))
        {
            var accruedTotal = AccrualCalculator.CalculateAccruedDays(
                employee,
                balance.LeaveType!,
                today);

            if (balance.TotalDays != accruedTotal)
            {
                balance.TotalDays = accruedTotal;
                balance.RemainingDays = accruedTotal - balance.UsedDays;
                changed = true;
            }
        }

        if (changed)
        {
            await _context.SaveChangesAsync();
        }
    }

    private async Task EnsureEmployeeExistsAsync(int employeeId)
    {
        var exists = await _context.Employees.AnyAsync(e => e.Id == employeeId);
        if (!exists)
        {
            throw new KeyNotFoundException($"Employee with id {employeeId} was not found.");
        }
    }

    private async Task EnsureLeaveTypeExistsAsync(int leaveTypeId)
    {
        var exists = await _context.LeaveTypes.AnyAsync(lt => lt.Id == leaveTypeId);
        if (!exists)
        {
            throw new KeyNotFoundException($"Leave type with id {leaveTypeId} was not found.");
        }
    }
}
