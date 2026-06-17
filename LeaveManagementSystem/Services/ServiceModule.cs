using LeaveDbContext.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Services.EmployeeServices;
using Services.LeaveBalanceServices;
using Services.LeaveRequestServices;
using Services.LeaveTypeServices;
using Services.SettlementServices;

namespace Services;

public static class ServiceModule
{
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddSingleton<ISettlementHistoryStore, InMemorySettlementHistoryStore>();

        services.AddScoped<ILeaveTypeService, LeaveTypeService>();
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<ILeaveBalanceService, LeaveBalanceService>();
        services.AddScoped<ILeaveRequestService, LeaveRequestService>();
        services.AddScoped<ISettlementService, SettlementService>();

        return services;
    }
}
