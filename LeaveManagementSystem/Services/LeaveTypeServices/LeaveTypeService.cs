using DataModel.TableModels;
using DTOs.LeaveTypeDtos;
using LeaveDbContext.Data;
using Microsoft.EntityFrameworkCore;
using Services.Helpers;

namespace Services.LeaveTypeServices;

public interface ILeaveTypeService
{
    Task<IEnumerable<LeaveType>> GetAllAsync();

    Task<LeaveType?> GetByIdAsync(int id);

    Task<LeaveType> CreateAsync(CreateLeaveTypeDto dto);

    Task<LeaveType?> UpdateAsync(int id, UpdateLeaveTypeDto dto);

    Task<bool> DeleteAsync(int id);
}

public class LeaveTypeService : ILeaveTypeService
{
    private readonly AppDbContext _context;

    public LeaveTypeService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<LeaveType>> GetAllAsync()
    {
        return await _context.LeaveTypes.AsNoTracking()
            .OrderBy(lt => lt.Name)
            .ToListAsync();
    }

    public async Task<LeaveType?> GetByIdAsync(int id)
    {
        return await _context.LeaveTypes.AsNoTracking()
            .FirstOrDefaultAsync(lt => lt.Id == id);
    }

    public async Task<LeaveType> CreateAsync(CreateLeaveTypeDto dto)
    {
        ValidateAccrualSettings(dto.IsAccrued, dto.AccrualRatePerMonth);

        var nameExists = await _context.LeaveTypes
            .AnyAsync(lt => lt.Name.ToLower() == dto.Name.ToLower());

        if (nameExists)
        {
            throw new InvalidOperationException($"Leave type '{dto.Name}' already exists.");
        }

        var leaveType = new LeaveType
        {
            Name = dto.Name.Trim(),
            DefaultDays = dto.DefaultDays,
            IsAccrued = dto.IsAccrued,
            AccrualRatePerMonth = dto.AccrualRatePerMonth
        };

        _context.LeaveTypes.Add(leaveType);
        await _context.SaveChangesAsync();

        await SeedBalancesForAllEmployeesAsync(leaveType);

        return leaveType;
    }

    public async Task<LeaveType?> UpdateAsync(int id, UpdateLeaveTypeDto dto)
    {
        ValidateAccrualSettings(dto.IsAccrued, dto.AccrualRatePerMonth);

        var leaveType = await _context.LeaveTypes.FindAsync(id);

        if (leaveType is null)
        {
            return null;
        }

        var nameExists = await _context.LeaveTypes
            .AnyAsync(lt => lt.Id != id && lt.Name.ToLower() == dto.Name.ToLower());

        if (nameExists)
        {
            throw new InvalidOperationException($"Leave type '{dto.Name}' already exists.");
        }

        leaveType.Name = dto.Name.Trim();
        leaveType.DefaultDays = dto.DefaultDays;
        leaveType.IsAccrued = dto.IsAccrued;
        leaveType.AccrualRatePerMonth = dto.AccrualRatePerMonth;

        await _context.SaveChangesAsync();

        return leaveType;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var leaveType = await _context.LeaveTypes.FindAsync(id);

        if (leaveType is null)
        {
            return false;
        }

        var inUse = await _context.LeaveBalances.AnyAsync(lb => lb.LeaveTypeId == id)
            || await _context.LeaveRequests.AnyAsync(lr => lr.LeaveTypeId == id);

        if (inUse)
        {
            throw new InvalidOperationException(
                "Cannot delete leave type because it is linked to leave balances or leave requests.");
        }

        _context.LeaveTypes.Remove(leaveType);
        await _context.SaveChangesAsync();

        return true;
    }

    private static void ValidateAccrualSettings(bool isAccrued, decimal accrualRatePerMonth)
    {
        if (isAccrued && accrualRatePerMonth <= 0)
        {
            throw new InvalidOperationException(
                "Accrued leave types must have an accrual rate greater than zero.");
        }
    }

    private async Task SeedBalancesForAllEmployeesAsync(LeaveType leaveType)
    {
        var employees = await _context.Employees.ToListAsync();
        if (employees.Count == 0)
        {
            return;
        }

        var today = DateTime.UtcNow.Date;

        foreach (var employee in employees)
        {
            var exists = await _context.LeaveBalances.AnyAsync(lb =>
                lb.EmployeeId == employee.Id && lb.LeaveTypeId == leaveType.Id);

            if (exists)
            {
                continue;
            }

            var totalDays = leaveType.IsAccrued
                ? AccrualCalculator.CalculateAccruedDays(employee, leaveType, today)
                : leaveType.DefaultDays;

            _context.LeaveBalances.Add(new LeaveBalance
            {
                EmployeeId = employee.Id,
                LeaveTypeId = leaveType.Id,
                TotalDays = totalDays,
                UsedDays = 0,
                RemainingDays = totalDays
            });
        }

        await _context.SaveChangesAsync();
    }
}
