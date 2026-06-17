using DataModel.TableModels;
using DTOs.EmployeeDtos;
using LeaveDbContext.Data;
using Microsoft.EntityFrameworkCore;
using Services.Helpers;

namespace Services.EmployeeServices;

public interface IEmployeeService
{
    Task<IEnumerable<Employee>> GetAllAsync();

    Task<Employee?> GetByIdAsync(int id);

    Task<Employee> CreateAsync(CreateEmployeeDto dto);

    Task<Employee?> UpdateAsync(int id, UpdateEmployeeDto dto);

    Task<bool> DeleteAsync(int id);
}

public class EmployeeService : IEmployeeService
{
    private readonly AppDbContext _context;

    public EmployeeService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Employee>> GetAllAsync()
    {
        return await _context.Employees.AsNoTracking()
            .OrderBy(e => e.FullName)
            .ToListAsync();
    }

    public async Task<Employee?> GetByIdAsync(int id)
    {
        return await _context.Employees.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task<Employee> CreateAsync(CreateEmployeeDto dto)
    {
        ValidateHireDate(dto.HireDate);
        await EnsureEmployeeCodeUniqueAsync(dto.EmployeeCode);

        var employee = MapToEntity(dto);

        _context.Employees.Add(employee);
        await _context.SaveChangesAsync();

        await SeedLeaveBalancesAsync(employee);

        return employee;
    }

    public async Task<Employee?> UpdateAsync(int id, UpdateEmployeeDto dto)
    {
        ValidateHireDate(dto.HireDate);

        var employee = await _context.Employees.FindAsync(id);
        if (employee is null)
        {
            return null;
        }

        await EnsureEmployeeCodeUniqueAsync(dto.EmployeeCode, id);

        employee.EmployeeCode = dto.EmployeeCode.Trim().ToUpperInvariant();
        employee.FullName = dto.FullName.Trim();
        employee.Email = dto.Email.Trim();
        employee.Department = dto.Department.Trim();
        employee.HireDate = dto.HireDate.Date;
        employee.IsActive = dto.IsActive;

        await _context.SaveChangesAsync();
        return employee;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var employee = await _context.Employees.FindAsync(id);
        if (employee is null)
        {
            return false;
        }

        _context.Employees.Remove(employee);
        await _context.SaveChangesAsync();
        return true;
    }

    private static void ValidateHireDate(DateTime hireDate)
    {
        if (hireDate.Date > DateTime.UtcNow.Date)
        {
            throw new InvalidOperationException("Hire date cannot be in the future.");
        }
    }

    private async Task EnsureEmployeeCodeUniqueAsync(string employeeCode, int? excludeId = null)
    {
        var normalized = employeeCode.Trim().ToUpperInvariant();
        var query = _context.Employees.Where(e => e.EmployeeCode == normalized);

        if (excludeId.HasValue)
        {
            query = query.Where(e => e.Id != excludeId.Value);
        }

        if (await query.AnyAsync())
        {
            throw new InvalidOperationException($"Employee code '{normalized}' already exists.");
        }
    }

    private static Employee MapToEntity(CreateEmployeeDto dto) =>
        new()
        {
            EmployeeCode = dto.EmployeeCode.Trim().ToUpperInvariant(),
            FullName = dto.FullName.Trim(),
            Email = dto.Email.Trim(),
            Department = dto.Department.Trim(),
            HireDate = dto.HireDate.Date,
            IsActive = dto.IsActive
        };

    private async Task SeedLeaveBalancesAsync(Employee employee)
    {
        var leaveTypes = await _context.LeaveTypes.AsNoTracking().ToListAsync();
        var today = DateTime.UtcNow.Date;

        foreach (var leaveType in leaveTypes)
        {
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
